/** @type {import('tailwindcss').Config} */
export default {
	darkMode: "class",
	content: [
		"./src/frontend/**/*.{ts}",
		"./src/ZyunSoft.Identity.Service/Razor/**/*.cshtml",
	],
	theme: {
		fontFamily: {
			sans: ["Montserrat Variable", "system-ui", "sans-serif"],
		},
		extend: {
			fontFamily: {
				montserrat: ["Montserrat Variable", "system-ui", "sans-serif"],
				oswald: ["Oswald Variable", "system-ui", "sans-serif"],
			},
		},
	},
	plugins: [],
};
