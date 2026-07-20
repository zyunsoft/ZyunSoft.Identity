# ZyunSoft.Identity.ApiClient

NuGet package with API client contracts for `ZyunSoft.Identity`.

## QR-підтвердження авторизації

Після створення auth flow закодуйте у QR значення, яке повертає
`AuthFlowQrCode.Create(authFlow)`. QR містить ідентифікатор flow та його
одноразовий секрет, тому не логуйтесь і не зберігайте його довше строку дії flow.

Користувач сканує код у Telegram Mini App Zyun ID. Після успішного
підтвердження сервіс доставляє ідентифікатор flow за налаштованим для проєкта
webhook або через брокер повідомлень.

## Надійна доставка результату авторизації

Повідомлення має вигляд `AuthFlowDeliveryDto`: `deliveryId`, `flowId` та
`attempt`. `deliveryId` не змінюється між повторними спробами, тому отримувач
має зберігати його та ігнорувати повторну обробку вже отриманої доставки.

Для webhook сервіс надсилає JSON-тіло й заголовки
`X-Zyun-Delivery-Id`, `X-Zyun-Delivery-Attempt` та
`X-Zyun-Signature`. Останній має формат `sha256=<hex>` і є HMAC-SHA-256 від
незмінених байтів HTTP-тіла. Для перевірки використовуйте
`AuthFlowDeliveryWebhookSignature.Verify(signature, projectSecret, body)` з
пакета ApiClient; вона обчислює ключ із секрету проєкта та порівнює підпис у
сталому часі. Лише після успішної перевірки обробляйте повідомлення. Відповідь `2xx`
підтверджує доставку; усі інші відповіді повторюються до завершення строку дії
auth flow.

Повідомлення RabbitMQ публікується як persistent, містить той самий JSON та
має `MessageId = deliveryId`. Канал використовує publisher confirms і
`mandatory`, тому відсутність маршруту або негативне підтвердження брокера
вважаються помилкою доставки та будуть повторені.
