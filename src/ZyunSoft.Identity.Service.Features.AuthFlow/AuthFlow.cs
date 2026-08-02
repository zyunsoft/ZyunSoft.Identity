using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.UserApproval;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;

namespace ZyunSoft.Identity.Service.Features.AuthFlow;

/// <summary>
/// Агрегат auth flow з типізованим поточним кроком.
/// </summary>
public sealed class AuthFlow
{
	private const int InitialLifetimeMinutes = 15;
	private const int MaximumLifetimeMinutes = 30;
	private const string IntegrationTestStatePrefix = "zyun-integration-test:";

	private AuthFlow(
		AuthFlowId id,
		ProjectId projectId,
		UserId? targetUserId,
		IpAddress ipAddress,
		string state,
		AuthFlowSecret secret,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		AuthFlowStep step)
	{
		ArgumentNullException.ThrowIfNull(id);
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(secret);
		ArgumentException.ThrowIfNullOrWhiteSpace(state);
		ArgumentNullException.ThrowIfNull(step);

		if (expiresAt <= createdAt)
		{
			throw new ArgumentException("Expiration must be after creation.", nameof(expiresAt));
		}

		Id = id;
		ProjectId = projectId;
		TargetUserId = targetUserId;
		IpAddress = ipAddress;
		State = state;
		Secret = secret;
		CreatedAt = createdAt;
		ExpiresAt = expiresAt;
		Step = step;
	}

	/// <summary>Ідентифікатор flow.</summary>
	public AuthFlowId Id { get; }

	/// <summary>Ідентифікатор проєкту.</summary>
	public ProjectId ProjectId { get; }

	/// <summary>Користувач, якому адресований flow, якщо його створено за нікнеймом.</summary>
	public UserId? TargetUserId { get; }

	/// <summary>IP-адреса, з якої розпочато flow.</summary>
	public IpAddress IpAddress { get; }

	/// <summary>Непрозорий стан цільового проєкта для callback.</summary>
	public string State { get; }

	/// <summary>Чи створено flow службовою сторінкою перевірки інтеграції.</summary>
	public bool IsIntegrationTest => State.StartsWith(IntegrationTestStatePrefix, StringComparison.Ordinal);

	/// <summary>Секрет flow.</summary>
	public AuthFlowSecret Secret { get; }

	/// <summary>Час створення flow.</summary>
	public DateTimeOffset CreatedAt { get; }

	/// <summary>Час завершення дії flow.</summary>
	public DateTimeOffset ExpiresAt { get; private set; }

	/// <summary>Типізований поточний крок flow.</summary>
	public AuthFlowStep Step { get; private set; }

	internal static AuthFlow Restore(
		AuthFlowId id,
		ProjectId projectId,
		UserId? targetUserId,
		IpAddress ipAddress,
		string state,
		AuthFlowSecret secret,
		DateTimeOffset createdAt,
		DateTimeOffset expiresAt,
		AuthFlowStep step)
	{
		return new AuthFlow(id, projectId, targetUserId, ipAddress, state, secret, createdAt, expiresAt, step);
	}

	/// <summary>Створює flow автентифікації.</summary>
	public static AuthFlow CreateAuthentication(
		ProjectId projectId,
		IpAddress ipAddress,
		string state = "identity",
		DateTimeOffset? createdAt = null)
	{
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;

		return Create(
			projectId,
			ipAddress,
			state,
			new AuthenticationStep(),
			actualCreatedAt);
	}

	/// <summary>Створює непрозорий state для службової перевірки інтеграції.</summary>
	public static string CreateIntegrationTestState()
	{
		return $"{IntegrationTestStatePrefix}{Guid.NewGuid():N}";
	}

	/// <summary>Створює flow реєстрації.</summary>
	public static AuthFlow CreateRegistration(
		ProjectId projectId,
		IpAddress ipAddress,
		Nickname nickname,
		string state = "identity",
		DateTimeOffset? createdAt = null)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;

		return Create(
			projectId,
			ipAddress,
			state,
			new RegistrationStep(new RegistrationStepData(nickname)),
			actualCreatedAt);
	}

	/// <summary>Створює flow додавання провайдера.</summary>
	public static AuthFlow CreateAddProvider(
		ProjectId projectId,
		IpAddress ipAddress,
		UserId userId,
		string state = "identity",
		DateTimeOffset? createdAt = null)
	{
		ArgumentNullException.ThrowIfNull(userId);
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;

		return Create(
			projectId,
			ipAddress,
			state,
			new AddProviderStep(new AddProviderStepData(userId)),
			actualCreatedAt);
	}

	/// <summary>Створює адресний запит на авторизацію для конкретного користувача.</summary>
	public static AuthFlow CreateUserApproval(
		ProjectId projectId,
		IpAddress ipAddress,
		UserId userId,
		string state = "identity",
		DateTimeOffset? createdAt = null)
	{
		ArgumentNullException.ThrowIfNull(userId);
		DateTimeOffset actualCreatedAt = createdAt ?? DateTimeOffset.UtcNow;

		return Create(projectId, ipAddress, state, new UserApprovalStep(userId), actualCreatedAt, userId);
	}

	/// <summary>Переходить до кроку реєстрації.</summary>
	public void StartRegistration(Nickname nickname)
	{
		ArgumentNullException.ThrowIfNull(nickname);
		_ = EnsureStep<AuthenticationStep>();
		Step = new RegistrationStep(new RegistrationStepData(nickname));
	}

	/// <summary>Повертається до кроку автентифікації.</summary>
	public void StartAuthentication()
	{
		_ = EnsureStep<RegistrationStep>();
		Step = new AuthenticationStep();
	}

	/// <summary>Починає вхід для користувача, якому адресовано запит авторизації.</summary>
	public void StartTargetUserAuthentication()
	{
		_ = EnsureStep<UserApprovalStep>();
		Step = new AuthenticationStep();
	}

	/// <summary>Переходить до кроку додавання провайдера.</summary>
	public void StartAddProvider(UserId userId)
	{
		ArgumentNullException.ThrowIfNull(userId);
		if (Step is not AuthenticationConfirmationStep and not TelegramQrAuthenticationConfirmationStep)
		{
			throw new AuthFlowInvalidTransitionException();
		}

		Step = new AddProviderStep(new AddProviderStepData(userId));
	}

	/// <summary>Фіксує результат автентифікації та переводить flow на підтвердження.</summary>
	public void CompleteAuthentication(UserId userId, ProviderIdentity providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(providerIdentity);
		_ = EnsureStep<AuthenticationStep>();
		if (TargetUserId is not null && TargetUserId != userId)
		{
			throw new AuthFlowTargetUserMismatchException();
		}
		Step = new AuthenticationConfirmationStep(userId, providerIdentity);
	}

	/// <summary>Підтверджує адресний запит авторизації від імені його одержувача.</summary>
	public void ApproveUserAuthorization(ProviderIdentity providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(providerIdentity);
		UserApprovalStep step = EnsureStep<UserApprovalStep>();
		Step = new AuthenticationConfirmationStep(step.UserId, providerIdentity);
	}

	/// <summary>
	/// Фіксує результат автентифікації, підтверджений у Telegram Mini App.
	/// </summary>
	public void CompleteTelegramQrAuthentication(UserId userId, ProviderIdentity providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(providerIdentity);
		_ = EnsureStep<AuthenticationStep>();
		Step = new TelegramQrAuthenticationConfirmationStep(userId, providerIdentity);
	}

	/// <summary>Фіксує результат реєстрації та переводить flow на підтвердження.</summary>
	public void CompleteRegistration(UserId userId, ProviderIdentity providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(userId);
		ArgumentNullException.ThrowIfNull(providerIdentity);
		RegistrationStep step = EnsureStep<RegistrationStep>();
		Step = new RegistrationConfirmationStep(userId, step.Data.Nickname, providerIdentity);
	}

	/// <summary>Фіксує результат додавання провайдера та переводить flow на підтвердження.</summary>
	public void CompleteAddProvider(ProviderIdentity providerIdentity)
	{
		ArgumentNullException.ThrowIfNull(providerIdentity);
		AddProviderStep step = EnsureStep<AddProviderStep>();
		Step = new AddProviderConfirmationStep(step.Data.UserId, providerIdentity);
	}

	/// <summary>Повертається до додавання способу входу, якщо обов'язкові провайдери ще відсутні.</summary>
	public void ContinueAddProvider()
	{
		AddProviderConfirmationStep step = EnsureStep<AddProviderConfirmationStep>();
		Step = new AddProviderStep(new AddProviderStepData(step.UserId));
	}

	/// <summary>Передає підтверджений результат авторизації цільовому проєкту.</summary>
	public void StartProjectConfirmation()
	{
		(UserId userId, ProviderIdentity providerIdentity) = Step switch
		{
			AuthenticationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			TelegramQrAuthenticationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			RegistrationConfirmationStep step => (step.UserId, step.ProviderIdentity),
			AddProviderConfirmationStep step => (step.UserId, step.ProviderIdentity),
			_ => throw new AuthFlowInvalidTransitionException()
		};

		Step = new ProjectConfirmationPendingStep(userId, providerIdentity);
	}

	/// <summary>Фіксує, що цільовий проєкт успішно створив свою сесію.</summary>
	public void CompleteProjectConfirmation()
	{
		ProjectConfirmationPendingStep step = EnsureStep<ProjectConfirmationPendingStep>();
		Step = new ProjectConfirmationCompletedStep(step.UserId, step.ProviderIdentity);
	}

	/// <summary>Продовжує flow у межах максимальної тривалості.</summary>
	public void Renew(DateTimeOffset? now = null)
	{
		DateTimeOffset actualNow = now ?? DateTimeOffset.UtcNow;
		if (actualNow >= ExpiresAt)
		{
			Step = new ExpiredStep();
			throw new AuthFlowExpiredException();
		}

		DateTimeOffset maximumExpiresAt = CreatedAt.AddMinutes(MaximumLifetimeMinutes);
		DateTimeOffset renewedExpiresAt = actualNow.AddMinutes(InitialLifetimeMinutes);
		ExpiresAt = renewedExpiresAt < maximumExpiresAt ? renewedExpiresAt : maximumExpiresAt;
	}

	private static AuthFlow Create(
		ProjectId projectId,
		IpAddress ipAddress,
		string state,
		AuthFlowStep step,
		DateTimeOffset createdAt,
		UserId? targetUserId = null)
	{
		return new AuthFlow(
			AuthFlowId.NewId(),
			projectId,
			targetUserId,
			ipAddress,
			state,
			AuthFlowSecret.NewSecret(),
			createdAt,
			createdAt.AddMinutes(InitialLifetimeMinutes),
			step);
	}

	private TStep EnsureStep<TStep>()
		where TStep : AuthFlowStep
	{
		return Step as TStep
			?? throw new AuthFlowInvalidTransitionException();
	}
}
