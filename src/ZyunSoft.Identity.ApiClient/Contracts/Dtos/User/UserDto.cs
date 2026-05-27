namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;

/// <summary>
/// Дані користувача.
/// </summary>
/// <param name="Id">Внутрішній ідентифікатор користувача.</param>
/// <param name="ExternalId">Зовнішній UUID ідентифікатор користувача.</param>
/// <param name="Nickname">Нікнейм користувача.</param>
/// <param name="Permissions">Обов'язкові права користувача у числовому flags-форматі.</param>
/// <param name="ExternalAccounts">Зовнішні акаунти користувача.</param>
public sealed record UserDto(
	long Id,
	Guid ExternalId,
	string Nickname,
	long Permissions,
	IReadOnlyCollection<UserExternalAccountDto> ExternalAccounts);
