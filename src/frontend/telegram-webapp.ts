interface TelegramWebApp {
	initData: string;
	ready(): void;
	expand(): void;
	showScanQrPopup(options: { text: string }, callback: (text: string) => boolean): void;
	closeScanQrPopup(): void;
	openLink(url: string): void;
}

interface TelegramWindow {
	WebApp?: TelegramWebApp;
}

interface TelegramAuthFlowPreview {
	projectName: string;
	projectDescription: string | null;
	nickname: string;
	requiresTotp: boolean;
	missingProviders: string[];
	continueUrl: string | null;
	isUserAuthorizationRequest: boolean;
}

interface TelegramAuthFlowConfirmation {
	isConfirmed: boolean;
	requiresBrowserCompletion: boolean;
	missingProviders: string[];
	continueUrl: string | null;
}

interface TelegramAuthFlowElement extends HTMLElement {
	dataset: DOMStringMap & {
		previewUrl: string;
		confirmUrl: string;
		rejectUrl: string;
		scanTitle: string;
		unavailableMessage: string;
		invalidMessage: string;
		notLinkedMessage: string;
		expiredMessage: string;
		errorMessage: string;
		totpErrorMessage: string;
		confirmLabel: string;
		scanAgainLabel: string;
		successMessage: string;
		rejectedMessage: string;
		browserCompletionMessage: string;
	};
}

declare global {
	interface Window {
		Telegram?: TelegramWindow;
	}
}

export function initializeTelegramWebApp(): void {
	const root = document.querySelector<TelegramAuthFlowElement>("[data-telegram-auth-flow]");
	if (root === null) {
		return;
	}

	const webApp = window.Telegram?.WebApp;
	const scanButton = requiredElement<HTMLButtonElement>(root, "[data-telegram-auth-scan]");
	const scanLabel = requiredElement<HTMLElement>(root, "[data-telegram-auth-scan-label]");
	const confirmButton = requiredElement<HTMLButtonElement>(root, "[data-telegram-auth-confirm]");
	const rejectButton = requiredElement<HTMLButtonElement>(root, "[data-telegram-auth-reject]");
	const continueButton = requiredElement<HTMLButtonElement>(root, "[data-telegram-auth-continue]");
	const details = requiredElement<HTMLElement>(root, "[data-telegram-auth-details]");
	const error = requiredElement<HTMLElement>(root, "[data-telegram-auth-error]");
	const success = requiredElement<HTMLElement>(root, "[data-telegram-auth-success]");
	const scanDescription = requiredElement<HTMLElement>(
		root,
		"[data-telegram-auth-scan-description]"
	);
	const project = requiredElement<HTMLElement>(root, "[data-telegram-auth-project]");
	const description = requiredElement<HTMLElement>(root, "[data-telegram-auth-description]");
	const nickname = requiredElement<HTMLElement>(root, "[data-telegram-auth-nickname]");
	const missing = requiredElement<HTMLElement>(root, "[data-telegram-auth-missing]");
	const providers = requiredElement<HTMLElement>(root, "[data-telegram-auth-providers]");
	const totp = requiredElement<HTMLElement>(root, "[data-telegram-auth-totp]");
	const totpInput = requiredElement<HTMLInputElement>(root, "[data-telegram-auth-totp-input]");
	let qrCode: string | undefined;
	let preview: TelegramAuthFlowPreview | undefined;

	if (webApp === undefined) {
		showError(root.dataset.unavailableMessage);
		scanButton.disabled = true;
		return;
	}

	const app = webApp;
	const page = root;
	app.ready();
	app.expand();

	scanButton.addEventListener("click", openScanner);
	openScanner();

	function openScanner(): void {
		clearFeedback();
		resetForScan();
		app.showScanQrPopup({ text: page.dataset.scanTitle }, (value) => {
			if (value.length === 0) {
				return true;
			}

			void loadPreview(value);
			return true;
		});
	}

	confirmButton.addEventListener("click", () => {
		if (qrCode !== undefined) {
			void confirm();
		}
	});
	rejectButton.addEventListener("click", () => {
		if (qrCode !== undefined) {
			void reject();
		}
	});

	continueButton.addEventListener("click", () => {
		if (preview?.continueUrl !== null && preview?.continueUrl !== undefined) {
			app.openLink(new URL(preview.continueUrl, window.location.origin).toString());
		}
	});

	async function loadPreview(value: string): Promise<void> {
		try {
			const response = await post(page.dataset.previewUrl, {
				initData: app.initData,
				qrCode: value,
			});
			if (!response.ok) {
				await showHttpError(response);
				return;
			}

			qrCode = value;
			const result = (await response.json()) as TelegramAuthFlowPreview;
			preview = result;
			project.textContent = result.projectName;
			description.textContent = result.projectDescription ?? "";
			description.hidden =
				result.projectDescription === null || result.projectDescription.length === 0;
			nickname.textContent = result.nickname;
			providers.textContent = result.missingProviders.join(", ");
			missing.hidden = result.missingProviders.length === 0;
			totp.hidden = result.missingProviders.length > 0 || !result.requiresTotp;
			details.hidden = false;
			scanDescription.hidden = true;
			scanButton.hidden = true;
			confirmButton.hidden = false;
			rejectButton.hidden = !result.isUserAuthorizationRequest;
			confirmButton.textContent =
				result.missingProviders.length > 0 ? continueButton.textContent : page.dataset.confirmLabel;
			continueButton.hidden = true;
		} catch {
			showError(page.dataset.errorMessage);
		}
	}

	async function reject(): Promise<void> {
		if (qrCode === undefined) {
			return;
		}

		clearFeedback();
		try {
			const response = await post(page.dataset.rejectUrl, { initData: app.initData, qrCode });
			if (!response.ok) {
				await showHttpError(response);
				return;
			}

			success.textContent = page.dataset.rejectedMessage;
			success.hidden = false;
			confirmButton.hidden = true;
			rejectButton.hidden = true;
			scanLabel.textContent = page.dataset.scanAgainLabel;
			scanButton.hidden = false;
		} catch {
			showError(page.dataset.errorMessage);
		}
	}

	async function confirm(): Promise<void> {
		if (qrCode === undefined) {
			return;
		}

		clearFeedback();
		try {
			const response = await post(page.dataset.confirmUrl, {
				initData: app.initData,
				qrCode,
				totpCode: totpInput.value,
			});
			if (!response.ok) {
				await showHttpError(response);
				return;
			}

			const result = (await response.json()) as TelegramAuthFlowConfirmation;
			if (result.isConfirmed) {
				success.textContent = result.requiresBrowserCompletion
					? page.dataset.browserCompletionMessage
					: page.dataset.successMessage;
				success.hidden = false;
				confirmButton.hidden = true;
				scanLabel.textContent = page.dataset.scanAgainLabel;
				scanButton.hidden = false;
				return;
			}

			if (result.continueUrl !== null) {
				preview = { ...preview!, continueUrl: result.continueUrl };
				continueButton.hidden = false;
			}
			confirmButton.hidden = true;
		} catch {
			showError(page.dataset.errorMessage);
		}
	}

	async function post(url: string, body: object): Promise<Response> {
		return await fetch(url, {
			method: "POST",
			headers: { "Content-Type": "application/json" },
			body: JSON.stringify(body),
		});
	}

	async function showHttpError(response: Response): Promise<void> {
		if (response.status === 422) {
			const body = (await response.json().catch(() => undefined)) as { code?: string } | undefined;
			showError(
				body?.code === "telegram_not_linked"
					? page.dataset.notLinkedMessage
					: page.dataset.totpErrorMessage
			);
			return;
		}

		showError(
			response.status === 404
				? page.dataset.expiredMessage
				: response.status === 401
					? page.dataset.unavailableMessage
					: page.dataset.invalidMessage
		);
	}

	function showError(message: string | undefined): void {
		error.textContent = message ?? page.dataset.errorMessage;
		error.hidden = false;
	}

	function clearFeedback(): void {
		error.hidden = true;
		success.hidden = true;
	}

	function resetForScan(): void {
		qrCode = undefined;
		preview = undefined;
		details.hidden = true;
		missing.hidden = true;
		totp.hidden = true;
		totpInput.value = "";
		confirmButton.hidden = true;
		rejectButton.hidden = true;
		continueButton.hidden = true;
		scanDescription.hidden = false;
	}
}

function requiredElement<T extends HTMLElement>(root: HTMLElement, selector: string): T {
	const element = root.querySelector<T>(selector);
	if (element === null) {
		throw new Error(`Missing Telegram WebApp element: ${selector}`);
	}

	return element;
}
