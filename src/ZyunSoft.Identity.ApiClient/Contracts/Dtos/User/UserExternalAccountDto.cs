namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>
/// Дані зовнішнього акаунта користувача.
/// </summary>
/// <param name="Provider">Провайдер зовнішнього акаунта у числовому форматі.</param>
/// <param name="ProviderId">Ідентифікатор користувача у провайдера.</param>
public sealed record UserExternalAccountDto(long Provider, string ProviderId);
