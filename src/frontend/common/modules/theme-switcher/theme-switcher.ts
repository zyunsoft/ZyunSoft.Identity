import { applyTheme, systemThemeQuery } from "./core/apply-theme";
import { getStoredTheme, setStoredTheme } from "./core/theme-storage";
import type { ThemeMode } from "./core/types";

export const registerThemeSwitcher = (Alpine: typeof import("alpinejs")) => {
	document.addEventListener("alpine:init", () => {
		Alpine.data("themeSwitcher", () => ({
			mode: "system" as ThemeMode,
			init() {
				this.mode = getStoredTheme() ?? "system";
				applyTheme(this.mode);

				systemThemeQuery.addEventListener("change", () => {
					if (this.mode === "system") {
						applyTheme("system");
					}
				});
			},
			setTheme(mode: ThemeMode) {
				this.mode = mode;
				setStoredTheme(mode);
				applyTheme(mode);
			},
			isActive(mode: ThemeMode) {
				return this.mode === mode;
			},
		}));
	});

	applyTheme(getStoredTheme() ?? "system");
};
