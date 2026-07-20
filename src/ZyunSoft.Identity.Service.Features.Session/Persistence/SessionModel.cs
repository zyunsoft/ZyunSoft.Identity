namespace ZyunSoft.Identity.Service.Features.Session.Persistence;

/// <summary>
/// Модель сесії для persistence-рівня.
/// </summary>
internal sealed record SessionModel
{
	/// <summary>
	/// Ідентифікатор сесії.
	/// </summary>
	public Guid Id { get; init; }

	/// <summary>
	/// Ідентифікатор користувача.
	/// </summary>
	public long UserId { get; init; }

	/// <summary>
	/// Ідентифікатор проєкта.
	/// </summary>
	public long ProjectId { get; init; }

	/// <summary>
	/// Провайдер сесії.
	/// </summary>
	public long Provider { get; init; }

	/// <summary>
	/// IP-адреса, з якої створено сесію.
	/// </summary>
	public string IpAddress { get; init; } = string.Empty;

	/// <summary>
	/// Хеш секрету сесії.
	/// </summary>
	public string SecretHash { get; init; } = string.Empty;

	/// <summary>
	/// Дата створення сесії.
	/// </summary>
	public DateTimeOffset CreatedAt { get; init; }

	/// <summary>
	/// Час останнього продовження сесії.
	/// </summary>
	public DateTimeOffset LastRenewedAt { get; init; }

	/// <summary>
	/// Дата завершення дії сесії.
	/// </summary>
	public DateTimeOffset ExpiresAt { get; init; }
}
