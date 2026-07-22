interface AuthorizationRequestUpdatesElement extends HTMLElement {
	dataset: DOMStringMap & {
		authorizationRequestUpdatesUrl?: string;
	};
}

/** Показує персональне сповіщення про новий запит на авторизацію. */
export function initializeAuthorizationRequestUpdates(): void {
	const root = document.querySelector<AuthorizationRequestUpdatesElement>("[data-authorization-request-updates-url]");
	const updatesUrl = root?.dataset.authorizationRequestUpdatesUrl;
	if (updatesUrl === undefined || updatesUrl.length === 0) {
		return;
	}

	const url = new URL(updatesUrl, window.location.origin);
	url.protocol = url.protocol === "https:" ? "wss:" : "ws:";
	let reconnectDelay = 1_000;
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
		socket.addEventListener("message", () => handleCreated());
		socket.addEventListener("close", () => {
			if (heartbeatId !== undefined) {
				window.clearInterval(heartbeatId);
				heartbeatId = undefined;
			}
			window.setTimeout(connect, reconnectDelay);
			reconnectDelay = Math.min(reconnectDelay * 2, 10_000);
		});
	}

	function handleCreated(): void {
		showToast();
		if (window.location.pathname === "/authorization-requests") {
			window.location.reload();
		}
	}

	function showToast(): void {
		const toast = document.createElement("a");
		toast.href = "/authorization-requests";
		toast.className = "ui-success fixed bottom-5 right-5 z-50 max-w-sm shadow-xl";
		toast.textContent = "Отримано новий запит на авторизацію. Відкрийте його для підтвердження.";
		document.body.append(toast);
		window.setTimeout(() => toast.remove(), 10_000);
	}
}
