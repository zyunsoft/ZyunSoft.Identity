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

Після `CreateSessionFromConfirmedAuthFlowAsync` збережіть повернуті `SessionCredentialsDto`. Вони
потрібні для запитів, що стосуються конкретного користувача:

```csharp
SessionCredentialsDto session = await identityClient.CreateSessionFromConfirmedAuthFlowAsync(flowId);

UserDto user = await identityClient.GetUserBySessionAsync(session);

if (await identityClient.IsSessionTwoFactorAuthenticationEnabledAsync(session))
{
    await identityClient.VerifySessionTwoFactorAuthenticationAsync(session, totpCode);
}

await identityClient.LogoutAsync(session);

UserDto? user = await identityClient.FindUserByProviderAsync(
    provider: 1, // Discord
    providerId: discordUserId);

UserDto? userById = await identityClient.FindUserByExternalIdAsync(userExternalId);
```

`LogoutAsync` завершує саме передану сесію. Identity перевіряє credentials
проєкта, належність сесії цьому проєкту та її секрет. Після успішного виклику
credentials сесії більше не можна використовувати.

Усі ці запити додатково автентифікуються секретом поточного проєкта.
`FindUserByProviderAsync` повертає `null`, якщо користувача з указаною парою
«провайдер + ідентифікатор» не знайдено. `FindUserByExternalIdAsync` так само
повертає `null`, якщо користувача з указаним UUID не знайдено.

Для адресного запиту авторизації використовуйте UUID користувача в Identity:

```csharp
AuthFlowStartDto flow = await identityClient.StartUserAuthorizationRequestByExternalIdAsync(
    userExternalId,
    clientIpAddress);
```

Після схвалення користувачем отримайте сесію через
`CreateSessionFromConfirmedAuthFlowAsync(flow.FlowId)`.

## Фонова перевірка користувачів

Для періодичного очищення локальних облікових записів передайте їхні UUID до
`FindExistingUserExternalIdsAsync`. Метод повертає лише UUID користувачів, які
досі існують в Identity; UUID, яких у відповіді немає, можна безпечно позначити
для видалення у своєму проєкті. Один запит містить до 500 UUID.

```csharp
IReadOnlySet<Guid> existingUserIds = await identityClient.FindExistingUserExternalIdsAsync(localUserIds);
IEnumerable<Guid> deletedUserIds = localUserIds.Where(id => !existingUserIds.Contains(id));
```

## Фонова перевірка сесій

`FindExistingSessionIdsAsync` повертає лише активні сесії, що належать саме
поточному проєкту. Це дає змогу безпечно очистити локальні дані про завершені,
прострочені або чужі сесії. За один запит можна передати до 500 UUID.

```csharp
IReadOnlySet<Guid> activeSessionIds = await identityClient.FindExistingSessionIdsAsync(localSessionIds);
IEnumerable<Guid> expiredOrTerminatedSessionIds = localSessionIds.Where(id => !activeSessionIds.Contains(id));
```

## QR-підтвердження авторизації

Після створення auth flow закодуйте у QR значення, яке повертає
`AuthFlowQrCode.Create(authFlow)`. QR містить ідентифікатор flow та його
одноразовий секрет, тому не логуйтесь і не зберігайте його довше строку дії flow.

Користувач сканує код у Telegram Mini App Zyun ID. Після успішного
підтвердження браузер перенаправляється на callback URL проєкта або подія
публікується через RabbitMQ — залежно від налаштувань проєкта.

Для режиму перенаправлення Identity додає до callback URL параметри `flowId` і
`state`. Під час скасування також додається `canceled=true`. Проєкт має зчитати
їх, перевірити власний `state` і викликати
`CreateSessionFromConfirmedAuthFlowAsync(flowId)` лише за відсутності
`canceled`. Для сервісного проєкта використовується маршрут `/auth/complete`.

## Надійна доставка подій проєкту

Identity доставляє такі типи подій:

- `auth-flow.confirmed` з тілом `AuthFlowDeliveryDto`;
- `auth-flow.cancelled` з тілом `AuthFlowLifecycleDeliveryDto`;
- `auth-flow.expired` з тілом `AuthFlowLifecycleDeliveryDto`;
- `session.terminated` з тілом `SessionTerminatedDeliveryDto`.

Для режиму Redirect `auth-flow.confirmed` надходить браузерним перенаправленням,
а всі фонові події надсилаються POST-запитом на `Event callback URL`, якщо він
налаштований. Для RabbitMQ усі події доставляються через outbox.

Для RabbitMQ тип події передається у `BasicProperties.Type`. `deliveryId` не змінюється між повторними спробами,
тому отримувач має зберігати його та ігнорувати повторну обробку вже отриманої
доставки. Для `session.terminated` потрібно завершити локальний доступ,
пов'язаний із переданим `sessionId`.

Приклад маршрутизації RabbitMQ-події:

```csharp
switch (eventType)
{
    case ProjectDeliveryEventTypes.AuthFlowConfirmed:
        AuthFlowDeliveryDto authFlow = JsonSerializer.Deserialize<AuthFlowDeliveryDto>(body)!;
        break;
    case ProjectDeliveryEventTypes.AuthFlowCancelled:
    case ProjectDeliveryEventTypes.AuthFlowExpired:
        AuthFlowLifecycleDeliveryDto lifecycle = JsonSerializer.Deserialize<AuthFlowLifecycleDeliveryDto>(body)!;
        break;
    case ProjectDeliveryEventTypes.SessionTerminated:
        SessionTerminatedDeliveryDto terminated = JsonSerializer.Deserialize<SessionTerminatedDeliveryDto>(body)!;
        await localSessionStore.TerminateAsync(terminated.SessionId);
        break;
}
```

Повідомлення RabbitMQ публікується як persistent, містить той самий JSON,
`MessageId = deliveryId` і тип події. Канал використовує publisher confirms і
`mandatory`, тому відсутність маршруту або негативне підтвердження брокера
вважаються помилкою доставки та будуть повторені.
