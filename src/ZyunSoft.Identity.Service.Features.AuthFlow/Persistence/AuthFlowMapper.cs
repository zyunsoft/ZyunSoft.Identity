using System.Text.Json;

using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Перетворює типізований auth flow у Redis-модель і назад.
/// </summary>
internal static class AuthFlowMapper
{
	private const string Authentication = "authentication";
	private const string UserApproval = "user_approval";
	private const string Registration = "registration";
	private const string AddProvider = "add_provider";
	private const string AuthenticationConfirmation = "authentication_confirmation";
	private const string TelegramQrAuthenticationConfirmation = "telegram_qr_authentication_confirmation";
	private const string RegistrationConfirmation = "registration_confirmation";
	private const string AddProviderConfirmation = "add_provider_confirmation";
	private const string ProjectConfirmationPending = "project_confirmation_pending";
	private const string ProjectConfirmationCompleted = "project_confirmation_completed";
	private const string Expired = "expired";

	public static AuthFlowModel ToModel(AuthFlow flow)
	{
		ArgumentNullException.ThrowIfNull(flow);

		string type;
		object data;
		switch (flow.Step)
		{
			case AuthenticationStep:
				type = Authentication;
				data = EmptyPayload.Instance;
				break;
			case UserApprovalStep step:
				type = UserApproval;
				data = new UserApprovalPayload(step.UserId.Value);
				break;
			case RegistrationStep step:
				type = Registration;
				data = new RegistrationPayload(step.Data.Nickname.Value);
				break;
			case AddProviderStep step:
				type = AddProvider;
				data = new AddProviderPayload(step.Data.UserId.Value);
				break;
			case AuthenticationConfirmationStep step:
				type = AuthenticationConfirmation;
				data = new ConfirmationPayload(step.UserId.Value, step.ProviderIdentity.Provider, step.ProviderIdentity.ProviderId);
				break;
			case TelegramQrAuthenticationConfirmationStep step:
				type = TelegramQrAuthenticationConfirmation;
				data = new ConfirmationPayload(step.UserId.Value, step.ProviderIdentity.Provider, step.ProviderIdentity.ProviderId);
				break;
			case RegistrationConfirmationStep step:
				type = RegistrationConfirmation;
				data = new RegistrationConfirmationPayload(step.UserId.Value, step.Nickname.Value, step.ProviderIdentity.Provider, step.ProviderIdentity.ProviderId);
				break;
			case AddProviderConfirmationStep step:
				type = AddProviderConfirmation;
				data = new ConfirmationPayload(step.UserId.Value, step.ProviderIdentity.Provider, step.ProviderIdentity.ProviderId);
				break;
			case ProjectConfirmationPendingStep step:
				type = ProjectConfirmationPending;
				data = new ConfirmationPayload(step.UserId.Value, step.ProviderIdentity.Provider, step.ProviderIdentity.ProviderId);
				break;
			case ProjectConfirmationCompletedStep step:
				type = ProjectConfirmationCompleted;
				data = new ConfirmationPayload(step.UserId.Value, step.ProviderIdentity.Provider, step.ProviderIdentity.ProviderId);
				break;
			case ExpiredStep:
				type = Expired;
				data = EmptyPayload.Instance;
				break;
			default:
				throw new InvalidOperationException("Unknown auth flow step.");
		}

		return new AuthFlowModel
		{
			Id = flow.Id.Value,
			ProjectId = flow.ProjectId.Value,
			TargetUserId = flow.TargetUserId?.Value,
			IpAddress = flow.IpAddress.Address,
			State = flow.State,
			Secret = flow.Secret.Value,
			CreatedAt = flow.CreatedAt,
			ExpiresAt = flow.ExpiresAt,
			StepType = type,
			StepData = JsonSerializer.Serialize(data)
		};
	}

	public static AuthFlow ToDomain(AuthFlowModel model)
	{
		ArgumentNullException.ThrowIfNull(model);
		using JsonDocument document = JsonDocument.Parse(model.StepData);
		JsonElement data = document.RootElement;
		AuthFlowStep step = model.StepType switch
		{
			Authentication => new AuthenticationStep(),
			UserApproval => new UserApprovalStep(new UserId(data.GetProperty("UserId").GetInt64())),
			Registration => new RegistrationStep(new RegistrationStepData(
				new Nickname(data.GetProperty("Nickname").GetString()!))),
			AddProvider => new AddProviderStep(new AddProviderStepData(
				new UserId(data.GetProperty("UserId").GetInt64()))),
			AuthenticationConfirmation => ToAuthenticationConfirmation(data),
			TelegramQrAuthenticationConfirmation => ToTelegramQrAuthenticationConfirmation(data),
			RegistrationConfirmation => ToRegistrationConfirmation(data),
			AddProviderConfirmation => ToAddProviderConfirmation(data),
			ProjectConfirmationPending => ToProjectConfirmationPending(data),
			ProjectConfirmationCompleted => ToProjectConfirmationCompleted(data),
			Expired => new ExpiredStep(),
			_ => throw new InvalidOperationException($"Unknown auth flow step type '{model.StepType}'.")
		};

		return AuthFlow.Restore(
			new AuthFlowId(model.Id),
			new ProjectId(model.ProjectId),
			model.TargetUserId is { } targetUserId ? new UserId(targetUserId) : null,
			new IpAddress(model.IpAddress),
			model.State,
			new AuthFlowSecret(model.Secret),
			model.CreatedAt,
			model.ExpiresAt,
			step);
	}

	private static AuthenticationConfirmationStep ToAuthenticationConfirmation(JsonElement data)
	{
		return new AuthenticationConfirmationStep(
			new UserId(data.GetProperty("UserId").GetInt64()),
			ToProviderIdentity(data));
	}

	private static TelegramQrAuthenticationConfirmationStep ToTelegramQrAuthenticationConfirmation(JsonElement data)
	{
		return new TelegramQrAuthenticationConfirmationStep(
			new UserId(data.GetProperty("UserId").GetInt64()),
			ToProviderIdentity(data));
	}

	private static RegistrationConfirmationStep ToRegistrationConfirmation(JsonElement data)
	{
		return new RegistrationConfirmationStep(
			new UserId(data.GetProperty("UserId").GetInt64()),
			new Nickname(data.GetProperty("Nickname").GetString()!),
			ToProviderIdentity(data));
	}

	private static AddProviderConfirmationStep ToAddProviderConfirmation(JsonElement data)
	{
		return new AddProviderConfirmationStep(
			new UserId(data.GetProperty("UserId").GetInt64()),
			ToProviderIdentity(data));
	}

	private static ProjectConfirmationPendingStep ToProjectConfirmationPending(JsonElement data)
	{
		return new ProjectConfirmationPendingStep(
			new UserId(data.GetProperty("UserId").GetInt64()),
			ToProviderIdentity(data));
	}

	private static ProjectConfirmationCompletedStep ToProjectConfirmationCompleted(JsonElement data)
	{
		return new ProjectConfirmationCompletedStep(
			new UserId(data.GetProperty("UserId").GetInt64()),
			ToProviderIdentity(data));
	}

	private static ProviderIdentity ToProviderIdentity(JsonElement data)
	{
		return new ProviderIdentity(
			(Provider)data.GetProperty("Provider").GetInt64(),
			data.GetProperty("ProviderId").GetString()!);
	}

	private sealed record EmptyPayload
	{
		public static EmptyPayload Instance { get; } = new();
	}

	private sealed record UserApprovalPayload(long UserId);

	private sealed record RegistrationPayload(string Nickname);

	private sealed record AddProviderPayload(long UserId);

	private sealed record ConfirmationPayload(long UserId, Provider Provider, string ProviderId);

	private sealed record RegistrationConfirmationPayload(long UserId, string Nickname, Provider Provider, string ProviderId);
}
