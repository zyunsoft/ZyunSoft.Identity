/** Очищає локально збережені credentials та стан сторінок перевірки API проєктів. */
export function clearProjectApiStorage(): void {
	for (let index = localStorage.length - 1; index >= 0; index--) {
		const key = localStorage.key(index);
		if (key?.startsWith("project-api-") === true) {
			localStorage.removeItem(key);
		}
	}
}
