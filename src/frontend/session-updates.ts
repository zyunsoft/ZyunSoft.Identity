interface SessionUpdatesElement extends HTMLElement {
	dataset: DOMStringMap & {
		sessionUpdatesUrl?: string;
	};
}

export function initializeSessionUpdates(): void {
	const root = document.querySelector<SessionUpdatesElement>("[data-session-updates-url]");
	const updatesUrl = root?.dataset.sessionUpdatesUrl;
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
