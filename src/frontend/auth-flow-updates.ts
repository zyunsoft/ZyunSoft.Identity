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

	const url = new URL(updatesUrl, window.location.origin);
	url.protocol = url.protocol === "https:" ? "wss:" : "ws:";

	let reconnectDelay = 1_000;
	let isReloading = false;
	connect();

	function connect(): void {
		const socket = new WebSocket(url);
		socket.addEventListener("open", () => {
			reconnectDelay = 1_000;
		});
		socket.addEventListener("message", () => {
			if (isReloading) {
				return;
			}

			isReloading = true;
			socket.close();
			window.location.reload();
		});
		socket.addEventListener("close", () => {
			if (!isReloading) {
				window.setTimeout(connect, reconnectDelay);
				reconnectDelay = Math.min(reconnectDelay * 2, 10_000);
			}
		});
	}
}
