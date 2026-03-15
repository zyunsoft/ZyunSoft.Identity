import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

const devIdentityHost = process.env.DEV_IDENTITY_HOST ?? "identity-dev.localhost";
const devViteHost = process.env.Vite__Server__Host ?? "vite-identity-dev.localhost";

export default defineConfig({
	base: "/",
	plugins: [tailwindcss()],
	publicDir: "./public",
	server: {
		host: "0.0.0.0",
		port: 5173,
		strictPort: true,
		origin: `https://${devViteHost}`,
		allowedHosts: [devIdentityHost, devViteHost],
		cors: {
			origin: [`https://${devIdentityHost}`],
		},
		hmr: {
			host: devViteHost,
			clientPort: 443,
			protocol: "wss",
		},
	},
	build: {
		outDir: "./src/ZyunSoft.Identity.Service/wwwroot",
		manifest: "manifest.json",
		emptyOutDir: true,
		rollupOptions: {
			input: [
				"./src/frontend/main.ts",
				"./src/frontend/pages/home/index.ts",
			],
			output: {
				assetFileNames: "[name]-[hash][extname]",
			},
		},
	},
});
