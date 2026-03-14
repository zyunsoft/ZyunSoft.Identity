import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

export default defineConfig({
	base: "/",
	plugins: [tailwindcss()],
	publicDir: "./public",
	build: {
		outDir: "./src/ZyunSoft.Identity.Service/wwwroot",
		manifest: "manifest.json",
		emptyOutDir: true,
		rollupOptions: {
			input: ["./src/frontend/main.ts"],
			output: {
				assetFileNames: "[name]-[hash][extname]",
			},
		},
	},
});
