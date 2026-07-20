import QRCode from "qrcode";

export function renderQrCodes(): void {
	for (const canvas of document.querySelectorAll<HTMLCanvasElement>("canvas[data-qr-code-uri]")) {
		const uri = canvas.dataset.qrCodeUri;
		if (uri === undefined || uri.length === 0) {
			continue;
		}

		void QRCode.toCanvas(canvas, uri, {
			width: 208,
			margin: 1,
			color: {
				dark: "#0f172a",
				light: "#ffffff"
			}
		});
	}
}
