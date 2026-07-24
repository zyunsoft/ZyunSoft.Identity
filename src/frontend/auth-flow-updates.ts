interface AuthFlowUpdatesElement extends HTMLElement {
	dataset: DOMStringMap & {
		authFlowUpdatesUrl?: string;
	};
}

export function initializeAuthFlowUpdates(): void {
	const root = document.querySelector<AuthFlowUpdatesElement>("[data-auth-flow-updates-url]");
	const updatesUrl = root?.dataset.authFlowUpdatesUrl;
	if (updatesUrl === undefined || updatesUrl.length === 0) {
		return;
	}

	const resolvedUpdatesUrl = updatesUrl;
	const url = new URL(resolvedUpdatesUrl, window.location.origin);
	url.protocol = url.protocol === "https:" ? "wss:" : "ws:";

	let reconnectDelay = 1_000;
	let isHandlingUpdate = false;
	let heartbeatId: number | undefined;
	connect();

	function connect(): void {
		const socket = new WebSocket(url);
		socket.addEventListener("open", () => {
			reconnectDelay = 1_000;
			heartbeatId = window.setInterval(() => {
				if (socket.readyState === WebSocket.OPEN) {
					socket.send('{"type":"ping"}');
				}
			}, 20_000);
		});
		socket.addEventListener("message", () => void handleUpdateAsync(socket));
		socket.addEventListener("close", () => {
			if (heartbeatId !== undefined) {
				window.clearInterval(heartbeatId);
				heartbeatId = undefined;
			}
			if (!isHandlingUpdate) {
				void checkStatusAsync();
				window.setTimeout(connect, reconnectDelay);
				reconnectDelay = Math.min(reconnectDelay * 2, 10_000);
			}
		});
	}

	async function checkStatusAsync(): Promise<void> {
		try {
			const response = await fetch(resolvedUpdatesUrl.replace(/\/updates$/, "/status"), {
				credentials: "same-origin",
				headers: { Accept: "application/json" },
			});
			if (!response.ok) {
				return;
			}

			const status = (await response.json()) as { updated?: boolean };
			if (status.updated === true && !isHandlingUpdate) {
				await handleUpdateAsync();
			}
		} catch {
			// Наступне перепідключення повторно перевірить стан на сервері.
		}
	}

	async function handleUpdateAsync(socket?: WebSocket): Promise<void> {
		if (isHandlingUpdate) {
			return;
		}

		isHandlingUpdate = true;
		socket?.close();
		if (await completeTelegramAuthenticationAsync()) {
			window.location.replace("/");
			return;
		}

		window.location.reload();
	}

	async function completeTelegramAuthenticationAsync(): Promise<boolean> {
		const token = document.querySelector<HTMLInputElement>(
			"input[name='__RequestVerificationToken']"
		)?.value;
		if (token === undefined || token.length === 0) {
			return false;
		}

		const completionUrl = resolvedUpdatesUrl.replace(
			/\/updates$/,
			"?handler=CompleteTelegramQrAuthentication"
		);
		try {
			const response = await fetch(completionUrl, {
				method: "POST",
				credentials: "same-origin",
				headers: { "Content-Type": "application/x-www-form-urlencoded" },
				body: new URLSearchParams({ __RequestVerificationToken: token }),
			});
			return response.status === 204;
		} catch {
			return false;
		}
	}
}
