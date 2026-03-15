import "./common/styles/index.css";
import "iconify-icon";

import "@fontsource-variable/montserrat/index.css";
import "@fontsource-variable/oswald/index.css";
import Alpine from "alpinejs";
import "htmx.org";

import { registerThemeSwitcher } from "./common/modules";

registerThemeSwitcher(Alpine);

window.Alpine = Alpine;

Alpine.start();
