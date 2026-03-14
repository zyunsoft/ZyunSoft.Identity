import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

export default defineConfig({
	base: "/dist/",
	plugins: [tailwindcss()],
	root: "src",
	publicDir: "./public",
	build: {
		outDir: "../src/ZyunSoft.Identity.Service/wwwroot/dist",
		manifest: true,
		emptyOutDir: true,
		rollupOptions: {
			input: ["./src/frontend/main.ts"],
			output: {
				assetFileNames: "[name]-[hash][extname]",
			},
		},
	},
});
