import "iconify-icon";
import "htmx.org";

import "@fontsource-variable/montserrat/index.css";
import "@fontsource-variable/oswald/index.css";
import "./styles/app.css";
import { initializeAuthFlowUpdates } from "./auth-flow-updates";
import { renderQrCodes } from "./qrcode";
import { initializeSessionUpdates } from "./session-updates";
import { initializeTelegramWebApp } from "./telegram-webapp";
import { initializeTelegramAuthorizationRequest } from "./telegram-authorization-request";
import { initializeUserAuthorizationRequestUpdates } from "./user-authorization-request-updates";
import { clearProjectApiStorage } from "./project-api-storage";

import Alpine from "alpinejs";
import persist from "@alpinejs/persist";

window.Alpine = Alpine;

Alpine.plugin(persist);

Alpine.start();

if (document.body.dataset.clearProjectApiStorage === "true") {
	clearProjectApiStorage();
}

renderQrCodes();
initializeAuthFlowUpdates();
initializeSessionUpdates();
initializeTelegramWebApp();
initializeTelegramAuthorizationRequest();
initializeUserAuthorizationRequestUpdates();

let targetHighlightTimeout: number | undefined;

function scrollToHashTarget(): void {
	const hash = window.location.hash;
	if (hash.length <= 1) {
		return;
	}

	const target = document.getElementById(decodeURIComponent(hash.slice(1)));
	if (target === null) {
		return;
	}

	target.classList.remove("ui-note--targeted");
	void target.offsetWidth;
	target.classList.add("ui-note--targeted");
	target.scrollIntoView({ behavior: "smooth", block: "start" });

	if (targetHighlightTimeout !== undefined) {
		window.clearTimeout(targetHighlightTimeout);
	}

	targetHighlightTimeout = window.setTimeout(() => {
		target.classList.remove("ui-note--targeted");
		targetHighlightTimeout = undefined;
	}, 1800);
}

document.addEventListener("submit", (event) => {
	if (
		!(event.target instanceof HTMLFormElement) ||
		!event.target.hasAttribute("data-clear-project-api-storage")
	) {
		return;
	}

	clearProjectApiStorage();
});

document.addEventListener("click", (event) => {
	if (!(event.target instanceof Element)) {
		return;
	}

	const toggle = document.querySelector<HTMLInputElement>("#main-navigation-toggle");
	if (toggle === null) {
		return;
	}

	if (
		event.target.closest("#main-navigation a[href]") !== null ||
		event.target.closest(".ui-topbar-inner") === null
	) {
		toggle.checked = false;
	}
});

document.addEventListener("keydown", (event) => {
	if (event.key !== "Escape") {
		return;
	}

	const toggle = document.querySelector<HTMLInputElement>("#main-navigation-toggle");
	if (toggle !== null) {
		toggle.checked = false;
	}
});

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
	window.setTimeout(scrollToHashTarget);
});

document.addEventListener("htmx:oobAfterSwap", (event) => {
	const element = (event as CustomEvent<{ elt: Element }>).detail.elt;
	if (element instanceof HTMLElement) {
		Alpine.initTree(element);
	}
});

document.addEventListener("htmx:historyRestore", () => {
	renderQrCodes();
	window.setTimeout(scrollToHashTarget);
});

window.addEventListener("hashchange", scrollToHashTarget);
window.setTimeout(scrollToHashTarget);
