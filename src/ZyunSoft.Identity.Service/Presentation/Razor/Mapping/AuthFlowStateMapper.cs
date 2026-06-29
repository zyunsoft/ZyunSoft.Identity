using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Presentation.Razor.Enums;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Mapping;

/// <summary>
/// Мапер domain auth flow у auth flow state.
/// </summary>
internal static class AuthFlowStateMapper
{
	/// <summary>
	/// Мапить auth flow у стан.
	/// </summary>
	internal static AuthFlowState Map(AuthFlow? authFlow)
	{
		if (authFlow is null)
		{
			return AuthFlowState.Missing;
		}

		return Map(authFlow.Data.Type, authFlow.Data.Status);
	}

	/// <summary>
	/// Мапить auth flow type/status у стан.
	/// </summary>
	internal static AuthFlowState Map(AuthFlowType? type, AuthFlowStatus? status)
	{
		if (type is null || status is null)
		{
			return AuthFlowState.Missing;
		}

		if (status is AuthFlowStatus.Succeeded)
		{
			return AuthFlowState.Confirm;
		}

		if (status is AuthFlowStatus.Confirmed)
		{
			return AuthFlowState.Confirmed;
		}

		if (status is AuthFlowStatus.Cancelled or AuthFlowStatus.Failed or AuthFlowStatus.Expired)
		{
			return AuthFlowState.Cancelled;
		}

		if (status is AuthFlowStatus.Pending)
		{
			return type switch
			{
				AuthFlowType.Authentication => AuthFlowState.Authentication,
				AuthFlowType.Registration => AuthFlowState.Registration,
				AuthFlowType.AddProvider => AuthFlowState.LinkRequired,
				_ => AuthFlowState.Authentication
			};
		}

		return AuthFlowState.Missing;
	}
}
