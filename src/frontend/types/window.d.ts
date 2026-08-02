import Alpine from "alpinejs";

declare global {
	interface Window {
		Alpine: typeof Alpine;
		Telegram?: TelegramWindow;
	}
}

interface TelegramWindow {
	WebApp?: TelegramWebApp;
}

interface TelegramWebApp {
	initData: string;
	ready(): void;
	expand(): void;
	openLink(url: string): void;
}

export {};
