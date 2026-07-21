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
			socket.close();
			window.location.reload();
		});
		socket.addEventListener("close", () => {
			if (heartbeatId !== undefined) {
				window.clearInterval(heartbeatId);
				heartbeatId = undefined;
			}
			if (!isReloading) {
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
			if (status.updated === true && !isReloading) {
				isReloading = true;
				window.location.reload();
			}
		} catch {
			// Наступне перепідключення повторно перевірить стан на сервері.
		}
	}
}
