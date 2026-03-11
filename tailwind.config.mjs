import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(__dirname, "..");
const contentGlobs = [
	"src/frontend/**/*.{html,js,ts,jsx,tsx}",
	"src/ZyunSoft.Identity.Service/Razor/**/*.{cshtml}",
];

/** @type {import('tailwindcss').Config} */
export default {
	darkMode: "class",
	content: {
		relative: false,
		files: contentGlobs.map((pattern) => path.resolve(repoRoot, pattern)),
	},
	theme: {
		fontFamily: {
			sans: ["Montserrat Variable", "system-ui", "sans-serif"],
		},
		extend: {
			fontFamily: {
				montserrat: ["Montserrat Variable", "system-ui", "sans-serif"],
				oswald: ["Oswald Variable", "system-ui", "sans-serif"],
			},
			colors: {
				surface: "rgb(var(--color-surface) / <alpha-value>)",
				panel: "rgb(var(--color-panel) / <alpha-value>)",
				border: "rgb(var(--color-border) / <alpha-value>)",
				foreground: "rgb(var(--color-foreground) / <alpha-value>)",
				muted: "rgb(var(--color-muted) / <alpha-value>)",
				subtle: "rgb(var(--color-subtle) / <alpha-value>)",
				contrast: "rgb(var(--color-contrast) / <alpha-value>)",
				accent: "rgb(var(--color-accent) / <alpha-value>)",
				"accent-strong": "rgb(var(--color-accent-strong) / <alpha-value>)",
				"accent-alt": "rgb(var(--color-accent-alt) / <alpha-value>)",
			},
		},
	},
	plugins: [],
};