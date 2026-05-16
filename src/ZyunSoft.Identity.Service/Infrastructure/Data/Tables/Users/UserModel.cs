namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Users;

/// <summary>
/// Модель користувача для persistence-рівня.
/// </summary>
internal sealed record UserModel(
	long Id,
	Guid ExternalId,
	string Nickname,
	long Permissions);
