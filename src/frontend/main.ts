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
	const root = document.documentElement;
	const previousScrollBehavior = root.style.scrollBehavior;
	root.style.scrollBehavior = "auto";
	window.scrollTo({ top: 0, left: 0, behavior: "auto" });
	root.style.scrollBehavior = previousScrollBehavior;
}

Alpine.start();
renderQrCodes();
initializeAuthFlowUpdates();
initializeSessionUpdates();
initializeTelegramWebApp();

document.addEventListener("htmx:beforeSwap", (event) => {
	const target = (event as CustomEvent<{ target: Element }>).detail.target;
	if (target instanceof HTMLElement) {
		scrollToPageStart();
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

document.addEventListener("htmx:historyRestore", () => {
	requestAnimationFrame(() => {
		renderQrCodes();
		scrollToPageStart();
	});
});
