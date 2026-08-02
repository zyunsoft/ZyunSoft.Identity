interface AuthorizationRequestElement extends HTMLElement {
	dataset: DOMStringMap & {
		flowId?: string;
		previewUrl?: string;
		confirmUrl?: string;
		rejectUrl?: string;
	};
}

/** Ініціалізує Telegram Mini App для адресного запиту на авторизацію. */
export function initializeTelegramAuthorizationRequest(): void {
	const root = document.querySelector<AuthorizationRequestElement>(
		"[data-telegram-authorization-request]"
	);
	if (root === null) {
		return;
	}

	const telegram = window.Telegram?.WebApp;
	const flowId = root.dataset.flowId;
	const previewUrl = root.dataset.previewUrl;
	const confirmUrl = root.dataset.confirmUrl;
	const rejectUrl = root.dataset.rejectUrl;
	if (
		telegram === undefined ||
		flowId === undefined ||
		previewUrl === undefined ||
		confirmUrl === undefined ||
		rejectUrl === undefined
	) {
		showError("Відкрийте цей запит через Telegram.");
		return;
	}
	const app = telegram;
	const requestFlowId = flowId;
	const requestPreviewUrl = previewUrl;
	const requestConfirmUrl = confirmUrl;
	const requestRejectUrl = rejectUrl;

	const error = requiredElement(root, "[data-telegram-request-error]");
	const success = requiredElement(root, "[data-telegram-request-success]");
	const details = requiredElement(root, "[data-telegram-request-details]");
	const project = requiredElement(root, "[data-telegram-request-project]");
	const description = requiredElement(root, "[data-telegram-request-description]");
	const totp = requiredElement(root, "[data-telegram-request-totp]");
	const totpInput = requiredElement<HTMLInputElement>(root, "[data-telegram-request-totp-input]");
	const actions = requiredElement(root, "[data-telegram-request-actions]");
	const confirm = requiredElement<HTMLButtonElement>(root, "[data-telegram-request-confirm]");
	const reject = requiredElement<HTMLButtonElement>(root, "[data-telegram-request-reject]");
	const continueButton = requiredElement<HTMLButtonElement>(
		root,
		"[data-telegram-request-continue]"
	);
	let continueUrl: string | undefined;
	app.ready();
	app.expand();
	void loadPreviewAsync();
	confirm.addEventListener("click", () => void confirmAsync());
	reject.addEventListener("click", () => void rejectAsync());
	continueButton.addEventListener("click", () => {
		if (continueUrl !== undefined) {
			app.openLink(new URL(continueUrl, window.location.origin).toString());
		}
	});

	async function loadPreviewAsync(): Promise<void> {
		try {
			const response = await postAsync(requestPreviewUrl, {
				initData: app.initData,
				flowId: requestFlowId,
			});
			if (!response.ok) {
				showError("Запит не знайдено або він уже неактуальний.");
				return;
			}
			const data = (await response.json()) as {
				projectName: string;
				projectDescription?: string | null;
				requiresTotp: boolean;
				continueUrl?: string | null;
			};
			project.textContent = data.projectName;
			description.textContent = data.projectDescription ?? "";
			details.hidden = false;
			continueUrl =
				typeof data.continueUrl === "string" && data.continueUrl.length > 0
					? data.continueUrl
					: undefined;
			const requiresBrowserCompletion = continueUrl !== undefined;
			totp.hidden = !data.requiresTotp || requiresBrowserCompletion;
			confirm.hidden = requiresBrowserCompletion;
			reject.hidden = requiresBrowserCompletion;
			continueButton.hidden = !requiresBrowserCompletion;
			actions.hidden = false;
		} catch {
			showError("Не вдалося завантажити запит. Спробуйте ще раз.");
		}
	}

	async function confirmAsync(): Promise<void> {
		setBusy(true);
		try {
			const response = await postAsync(requestConfirmUrl, {
				initData: app.initData,
				flowId: requestFlowId,
				totpCode: totpInput.value,
			});
			if (response.status === 422) {
				showError("Вкажіть чинний шестизначний код із застосунку.");
				return;
			}
			if (!response.ok) {
				showError("Не вдалося підтвердити запит. Спробуйте ще раз.");
				return;
			}
			const data = (await response.json()) as {
				isConfirmed: boolean;
				missingProviders: string[];
				continueUrl?: string;
				requiresBrowserCompletion: boolean;
			};
			if (!data.isConfirmed && data.continueUrl !== undefined) {
				window.open(data.continueUrl, "_blank");
				showSuccess(
					`Потрібно підключити: ${data.missingProviders.join(", ")}. Продовжте у браузері.`
				);
				return;
			}
			if (data.requiresBrowserCompletion && data.continueUrl !== undefined) {
				window.location.replace(new URL(data.continueUrl, window.location.origin).toString());
				return;
			}
			showSuccess("Авторизацію підтверджено. Можна повернутися до проєкту.");
		} catch {
			showError("Не вдалося підтвердити запит. Спробуйте ще раз.");
		} finally {
			setBusy(false);
		}
	}

	async function rejectAsync(): Promise<void> {
		setBusy(true);
		try {
			const response = await postAsync(requestRejectUrl, {
				initData: app.initData,
				flowId: requestFlowId,
			});
			if (!response.ok) {
				showError("Не вдалося відхилити запит. Спробуйте ще раз.");
				return;
			}
			showSuccess("Запит відхилено.");
		} catch {
			showError("Не вдалося відхилити запит. Спробуйте ще раз.");
		} finally {
			setBusy(false);
		}
	}

	async function postAsync(url: string, body: object): Promise<Response> {
		return fetch(url, {
			method: "POST",
			headers: { "Content-Type": "application/json" },
			body: JSON.stringify(body),
		});
	}

	function showError(message: string): void {
		error.textContent = message;
		error.hidden = false;
		success.hidden = true;
	}

	function showSuccess(message: string): void {
		success.textContent = message;
		success.hidden = false;
		error.hidden = true;
		actions.hidden = true;
	}

	function setBusy(isBusy: boolean): void {
		confirm.disabled = isBusy;
		reject.disabled = isBusy;
	}
}

function requiredElement<TElement extends HTMLElement>(root: Element, selector: string): TElement {
	const element = root.querySelector<TElement>(selector);
	if (element === null) {
		throw new Error(`Елемент ${selector} не знайдено.`);
	}

	return element;
}
