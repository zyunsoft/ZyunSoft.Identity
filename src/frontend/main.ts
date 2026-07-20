import "iconify-icon";
import "htmx.org";

import "@fontsource-variable/montserrat/index.css";
import "@fontsource-variable/oswald/index.css";
import "./styles/app.css";
import { initializeAuthFlowUpdates } from "./auth-flow-updates";
import { renderQrCodes } from "./qrcode";
import { initializeTelegramWebApp } from "./telegram-webapp";

import Alpine from "alpinejs";

window.Alpine = Alpine;

Alpine.start();
renderQrCodes();
initializeAuthFlowUpdates();
initializeTelegramWebApp();
