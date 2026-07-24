import Alpine from "alpinejs";

interface UserAuthorizationRequestUpdatesElement extends HTMLElement {
	dataset: DOMStringMap & {
		userAuthorizationRequestUpdatesUrl?: string;
		userAuthorizationRequestReceivedMessage?: string;
	};
}

export function initializeUserAuthorizationRequestUpdates(): void {
	const root = document.querySelector<UserAuthorizationRequestUpdatesElement>(
		"[data-user-authorization-request-updates-url]"
	);
	const updatesUrl = root?.dataset.userAuthorizationRequestUpdatesUrl;
	if (updatesUrl === undefined || updatesUrl.length === 0) {
		return;
	}

	const receivedMessage = root?.dataset.userAuthorizationRequestReceivedMessage ?? "";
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
		socket.addEventListener("message", () => void handleCreatedAsync(receivedMessage));
		socket.addEventListener("close", () => {
			if (heartbeatId !== undefined) {
				window.clearInterval(heartbeatId);
				heartbeatId = undefined;
			}
			window.setTimeout(connect, reconnectDelay);
			reconnectDelay = Math.min(reconnectDelay * 2, 10_000);
		});
	}
}

async function handleCreatedAsync(receivedMessage: string): Promise<void> {
	showToast(receivedMessage);
	if (window.location.pathname !== "/authorization-requests") {
		return;
	}

	const target = document.querySelector<HTMLElement>("#page-content");
	if (target === null) {
		return;
	}

	try {
		const response = await fetch("/authorization-requests", {
			credentials: "same-origin",
			headers: { "HX-Request": "true" },
		});
		if (!response.ok) {
			return;
		}

		const documentFragment = new DOMParser().parseFromString(await response.text(), "text/html");
		const content = documentFragment.querySelector("section.ui-card");
		if (content === null) {
			return;
		}

		Alpine.destroyTree(target);
		target.innerHTML = content.outerHTML;
		Alpine.initTree(target);
	} catch {
		// Наступне повідомлення або ручний перехід покаже актуальний список.
	}
}

function showToast(message: string): void {
	const region = document.querySelector<HTMLElement>("#application-toasts");
	if (region === null) {
		return;
	}

	const toast = document.createElement("div");
	toast.className =
		"pointer-events-auto rounded-2xl border border-cyan-300/45 bg-slate-900/95 px-4 py-3 text-sm font-semibold text-cyan-50 shadow-2xl shadow-slate-950/50 backdrop-blur";
	toast.role = "status";
	toast.textContent = message;
	region.append(toast);
	window.setTimeout(() => toast.remove(), 6_000);
}
