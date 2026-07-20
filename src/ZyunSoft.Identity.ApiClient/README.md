# ZyunSoft.Identity.ApiClient

NuGet package with API client contracts for `ZyunSoft.Identity`.

## Підключення клієнта

```csharp
using ZyunSoft.Identity.ApiClient.Extensions;

builder.Services.AddZyunSoftIdentityClient(options =>
{
    options.BaseAddress = new Uri("https://identity.zyunsoft.dev/");
    options.ProjectExternalId = projectExternalId;
    options.ProjectSecret = projectSecret;
});
```

## Двоетапна перевірка та пошук користувача

Після `ConfirmAuthFlowAsync` збережіть повернуті `SessionCredentialsDto`. Вони
потрібні для запитів, що стосуються конкретного користувача:

```csharp
SessionCredentialsDto session = await identityClient.ConfirmAuthFlowAsync(flowId);

UserDto user = await identityClient.GetUserBySessionAsync(session);

if (await identityClient.IsSessionTwoFactorAuthenticationEnabledAsync(session))
{
    await identityClient.VerifySessionTwoFactorAuthenticationAsync(session, totpCode);
}

UserDto? user = await identityClient.FindUserByProviderAsync(
    provider: 1, // Discord
    providerId: discordUserId);
```

Усі ці запити додатково автентифікуються секретом поточного проєкта.
`FindUserByProviderAsync` повертає `null`, якщо користувач не знайдений або не
має активної сесії саме в цьому проєкті.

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
