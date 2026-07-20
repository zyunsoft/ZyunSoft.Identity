import "iconify-icon";
import "htmx.org";

import "@fontsource-variable/montserrat/index.css";
import "@fontsource-variable/oswald/index.css";
import "./styles/app.css";
import { renderQrCodes } from "./qrcode";

import Alpine from "alpinejs";

window.Alpine = Alpine;

Alpine.start();
renderQrCodes();
