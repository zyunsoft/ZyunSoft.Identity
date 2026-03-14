/** @type {import('tailwindcss').Config} */
export default {
	darkMode: "class",
	content: [
		"./src/frontend/**/*.{html,js,ts,jsx,tsx}",
		"./src/ZyunSoft.Identity.Service/Presentation/Http/Razor/**/*.cshtml",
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
