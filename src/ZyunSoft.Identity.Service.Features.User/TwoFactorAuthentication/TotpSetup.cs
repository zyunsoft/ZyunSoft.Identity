namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;

/// <summary>
/// Дані для підключення застосунку-автентифікатора.
/// </summary>
/// <param name="Secret">Ключ для ручного додавання в застосунок.</param>
/// <param name="Uri">Стандартне otpauth-посилання.</param>
public sealed record TotpSetup(string Secret, Uri Uri);
