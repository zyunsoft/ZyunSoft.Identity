namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ExternalId;

/// <summary>
/// Ідентифікатор auth flow.
/// </summary>
public sealed record AuthFlowIdVO : ExternalIdVO
{
	/// <summary>
	/// Створює ідентифікатор auth flow.
	/// </summary>
	/// <param name="value">UUID значення ідентифікатора.</param>
	public AuthFlowIdVO(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий ідентифікатор auth flow.
	/// </summary>
	/// <returns>Новий ідентифікатор auth flow.</returns>
	public static AuthFlowIdVO NewId()
	{
		return new AuthFlowIdVO(Guid.NewGuid());
	}
}
