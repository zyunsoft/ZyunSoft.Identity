using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Features.AuthFlow;

/// <summary>
/// Ідентифікатор auth flow.
/// </summary>
public sealed record AuthFlowId : Uuid
{
	/// <summary>
	/// Створює ідентифікатор auth flow.
	/// </summary>
	/// <param name="value">UUID значення ідентифікатора.</param>
	public AuthFlowId(Guid value) : base(value)
	{
	}

	/// <summary>
	/// Створює новий ідентифікатор auth flow.
	/// </summary>
	/// <returns>Новий ідентифікатор auth flow.</returns>
	public static AuthFlowId NewId()
	{
		return new AuthFlowId(Guid.NewGuid());
	}
}
