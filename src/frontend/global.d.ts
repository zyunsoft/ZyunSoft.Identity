import Alpine from "alpinejs";

declare global {
	declare module "*.css";

	interface Window {
		Alpine: typeof Alpine;
	}
}
