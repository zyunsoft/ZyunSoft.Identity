import "iconify-icon";
import "htmx.org";

import "@fontsource-variable/montserrat/index.css";
import "@fontsource-variable/oswald/index.css";
import "./styles/app.css";
import { initializeAuthFlowUpdates } from "./auth-flow-updates";
import { renderQrCodes } from "./qrcode";
import { initializeSessionUpdates } from "./session-updates";
import { initializeTelegramWebApp } from "./telegram-webapp";

import Alpine from "alpinejs";

window.Alpine = Alpine;

function scrollToPageStart(): void {
	document.documentElement.scrollTop = 0;
	document.body.scrollTop = 0;
}

Alpine.start();
renderQrCodes();
initializeAuthFlowUpdates();
initializeSessionUpdates();
initializeTelegramWebApp();

document.addEventListener("htmx:beforeSwap", (event) => {
	const target = (event as CustomEvent<{ target: Element }>).detail.target;
	if (target instanceof HTMLElement) {
		Alpine.destroyTree(target);
	}
});

document.addEventListener("htmx:afterSwap", (event) => {
	const target = (event as CustomEvent<{ target: Element }>).detail.target;
	if (!(target instanceof HTMLElement)) {
		return;
	}

	Alpine.initTree(target);
	renderQrCodes(target);
});

document.addEventListener("htmx:afterSettle", () => {
	requestAnimationFrame(() => {
		requestAnimationFrame(scrollToPageStart);
	});
});

document.addEventListener("htmx:historyRestore", () => {
	requestAnimationFrame(() => {
		renderQrCodes();
		scrollToPageStart();
	});
});
