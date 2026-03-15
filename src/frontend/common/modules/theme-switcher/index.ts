import "./styles.css";

export { registerThemeSwitcher } from "./theme-switcher";
export { applyTheme, getResolvedTheme, systemThemeQuery } from "./core/apply-theme";
export {
	getStoredTheme,
	setStoredTheme,
	THEME_STORAGE_KEY,
} from "./core/theme-storage";
export type { ThemeMode } from "./core/types";
