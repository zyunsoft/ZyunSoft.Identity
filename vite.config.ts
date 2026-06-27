import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

function requireEnv(name: string): string {
	const value = process.env[name];

	if (!value) {
		throw new Error(`Потрібно задати змінну оточення ${name}.`);
	}

	return value;
}

const identityHost = requireEnv("IDENTITY_HOST");
const viteHost = requireEnv("Vite__Server__Host");

export default defineConfig({
	base: "/",
	plugins: [tailwindcss()],
	publicDir: "./public",
	server: {
		host: "0.0.0.0",
		port: 5173,
		strictPort: true,
		origin: `https://${viteHost}`,
		allowedHosts: [identityHost, viteHost],
		cors: {
			origin: [`https://${identityHost}`],
		},
		hmr: {
			host: viteHost,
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
			],
			output: {
				assetFileNames: "[name]-[hash][extname]",
			},
		},
	},
});
