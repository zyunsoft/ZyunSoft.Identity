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

function disableBoostForForms(root: ParentNode): void {
	for (const form of root.querySelectorAll<HTMLFormElement>("form:not([data-hx-navigation-form])")) {
		form.setAttribute("hx-boost", "false");
	}
}

disableBoostForForms(document);
Alpine.start();
renderQrCodes();
initializeAuthFlowUpdates();
initializeSessionUpdates();
initializeTelegramWebApp();

document.addEventListener("htmx:afterSwap", (event) => {
	const target = (event as CustomEvent<{ target: Element }>).detail.target;
	if (!(target instanceof HTMLElement)) {
		return;
	}

	disableBoostForForms(target);
	Alpine.initTree(target);
	renderQrCodes(target);
	const navigation = document.getElementById("main-navigation");
	if (navigation !== null) {
		Alpine.initTree(navigation);
	}
	window.scrollTo({ top: 0, behavior: "instant" });
});

document.addEventListener("htmx:historyRestore", () => {
	requestAnimationFrame(() => renderQrCodes());
});
