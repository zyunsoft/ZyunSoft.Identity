import type { ThemeMode } from "./types";

export const THEME_STORAGE_KEY = "zyun-id-theme";

const isThemeMode = (value: string | null): value is ThemeMode =>
	value === "light" || value === "dark" || value === "system";

export const getStoredTheme = (): ThemeMode | null => {
	const storedTheme = localStorage.getItem(THEME_STORAGE_KEY);

	return isThemeMode(storedTheme) ? storedTheme : null;
};

export const setStoredTheme = (mode: ThemeMode) => {
	localStorage.setItem(THEME_STORAGE_KEY, mode);
};
