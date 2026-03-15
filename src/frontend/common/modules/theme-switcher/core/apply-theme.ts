import type { ThemeMode } from "./types";

export const systemThemeQuery = window.matchMedia("(prefers-color-scheme: dark)");

export const getResolvedTheme = (mode: ThemeMode) =>
	mode === "system" ? (systemThemeQuery.matches ? "dark" : "light") : mode;

export const applyTheme = (mode: ThemeMode) => {
	const resolvedTheme = getResolvedTheme(mode);

	document.documentElement.classList.toggle("dark", resolvedTheme === "dark");
	document.documentElement.dataset.theme = resolvedTheme;
	document.documentElement.dataset.themeMode = mode;
};
