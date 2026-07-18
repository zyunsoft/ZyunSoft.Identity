using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Uuid;

namespace ZyunSoft.Identity.Service.Features.AuthFlow;

/// <summary>
/// Ідентифікатор auth flow.
/// </summary>
public sealed record AuthFlowId(Guid Value) : Uuid(Value)
{
	/// <summary>Створює новий ідентифікатор.</summary>
	public static AuthFlowId NewId()
	{
		return new AuthFlowId(Guid.NewGuid());
	}
}
