import { clearProjectApiStorage } from "./project-api-storage";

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
		socket.addEventListener("message", () => {
			if (isReloading) {
				return;
			}

			isReloading = true;
			clearProjectApiStorage();
			socket.close();
			window.location.reload();
		});
		socket.addEventListener("close", () => {
			if (heartbeatId !== undefined) {
				window.clearInterval(heartbeatId);
				heartbeatId = undefined;
			}
			if (!isReloading) {
				void checkSessionAsync();
				window.setTimeout(connect, reconnectDelay);
				reconnectDelay = Math.min(reconnectDelay * 2, 10_000);
			}
		});
	}

	async function checkSessionAsync(): Promise<void> {
		try {
			const response = await fetch("/session/status", { credentials: "same-origin" });
			if (
				(response.redirected || response.status === 401 || response.status === 403) &&
				!isReloading
			) {
				isReloading = true;
				clearProjectApiStorage();
				window.location.reload();
			}
		} catch {
			// Наступне перепідключення повторно перевірить сесію.
		}
	}
}
