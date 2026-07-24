import QRCode from "qrcode";

export function renderQrCodes(root: ParentNode = document): void {
	for (const image of root.querySelectorAll<HTMLImageElement>("img[data-qr-code-uri]")) {
		const uri = image.dataset.qrCodeUri;
		if (uri === undefined || uri.length === 0) {
			continue;
		}

		void QRCode.toDataURL(uri, {
			width: 208,
			margin: 1,
			color: {
				dark: "#0f172a",
				light: "#ffffff",
			},
		}).then((dataUri) => {
			image.src = dataUri;
		});
	}
}
