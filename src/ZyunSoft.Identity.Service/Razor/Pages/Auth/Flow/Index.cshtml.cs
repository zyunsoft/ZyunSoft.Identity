using System.Globalization;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.ApiClient.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Http.Telegram;
using ZyunSoft.Identity.Service.Http.Turnstile;
using ZyunSoft.Identity.Service.Localization.CurrentLanguage;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Auth.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;
using ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest;
using ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration;

namespace ZyunSoft.Identity.Service.Razor.Pages.Auth.Flow;

/// <summary>
/// Відображає поточний крок auth flow.
/// </summary>
[AllowAnonymous]
public sealed class IndexModel(
	RenewAuthFlowWorkflow renewAuthFlowWorkflow,
	StartRegistrationWorkflow startRegistrationWorkflow,
	ReturnToAuthenticationWorkflow returnToAuthenticationWorkflow,
	ContinueAuthenticatedAuthFlowWorkflow continueAuthenticatedAuthFlowWorkflow,
	GetAuthFlowConfirmationStatusWorkflow getAuthFlowConfirmationStatusWorkflow,
	ConfirmIdentityAuthenticationWorkflow confirmIdentityAuthenticationWorkflow,
	EnqueueProjectAuthenticationDeliveryWorkflow enqueueProjectAuthenticationDeliveryWorkflow,
	AuthFlowDeliveryRepository authFlowDeliveryRepository,
	CancelAuthFlowWorkflow cancelAuthFlowWorkflow,
	ProjectRepository projectRepository,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	CurrentLanguageContext currentLanguageContext,
	ExternalAuthenticationStateService externalAuthenticationStateService,
	ExternalAuthenticationProviders externalAuthenticationProviders,
	AuthFlowBrowserContext authFlowBrowserContext,
	GetAddProviderStatusWorkflow getAddProviderStatusWorkflow,
	UserTotpAuthentication userTotpAuthentication,
	TelegramBotOptions telegramBotOptions,
	ProjectAuthenticationTestContext projectAuthenticationTestContext,
	ProjectApiTestClientFactory projectApiTestClientFactory,
	IAuthenticationService authenticationService,
	TurnstileVerificationService turnstileVerificationService,
	IStringLocalizer<AuthResource> localizer) : PageModel
{
	/// <summary>
	/// Ідентифікатор auth flow.
	/// </summary>
	public Guid FlowId { get; private set; }

	/// <summary>
	/// Поточний крок auth flow.
	/// </summary>
	public AuthFlowStep? Step { get; private set; }

	/// <summary>
	/// Стан способів входу на кроці додавання провайдера.
	/// </summary>
	public AddProviderStatus? AddProviderStatus { get; private set; }

	/// <summary>
	/// Дані для кроку підтвердження авторизації.
	/// </summary>
	public AuthFlowConfirmationStatus? ConfirmationStatus { get; private set; }

	/// <summary>
	/// Чи потрібно ввести TOTP-код для підтвердження авторизації.
	/// </summary>
	public bool RequiresTotpCode { get; private set; }

	/// <summary>Значення QR-коду для підтвердження через Telegram Mini App.</summary>
	public string? TelegramQrCodeValue { get; private set; }

	/// <summary>Чи доступне підтвердження через Telegram Mini App.</summary>
	public bool CanUseTelegramQr => telegramBotOptions.IsConfigured;

	/// <summary>Публічна адреса Telegram-бота для відкриття сканера.</summary>
	public Uri? TelegramBotUri => telegramBotOptions.GetBotUri();

	/// <summary>Чи належить auth flow системному проєкту.</summary>
	public bool IsServiceProjectFlow { get; private set; }

	/// <summary>Чи створено flow через перевірку інтеграції власного проєкта.</summary>
	public bool IsProjectAuthenticationTest { get; private set; }

	/// <summary>Чи налаштовано доставку результату авторизації до цільового проєкта.</summary>
	public bool IsProjectAuthenticationBrokerCompletionEnabled { get; private set; }

	/// <summary>Ідентифікатор сесії, створеної під час перевірки інтеграції.</summary>
	public string? TestSessionId => TempData["project-authentication-test-session-id"] as string;

	/// <summary>Одноразовий секрет сесії, створеної під час перевірки інтеграції.</summary>
	public string? TestSessionSecret => TempData["project-authentication-test-session-secret"] as string;

	/// <summary>
	/// Нікнейм для переходу до реєстрації.
	/// </summary>
	[BindProperty]
	public string? Nickname { get; set; }

	/// <summary>
	/// Код TOTP з застосунку-автентифікатора.
	/// </summary>
	[BindProperty]
	public string? TotpCode { get; set; }

	/// <summary>
	/// Одноразовий токен Cloudflare Turnstile.
	/// </summary>
	[BindProperty]
	public string? TurnstileToken { get; set; }

	/// <summary>
	/// Повідомлення про результат зовнішньої автентифікації.
	/// </summary>
	[TempData]
	public string? ExternalAuthenticationError { get; set; }

	/// <summary>
	/// Визначає, чи доступний зовнішній провайдер для входу.
	/// </summary>
	/// <param name="provider">Провайдер для перевірки.</param>
	/// <returns><see langword="true"/>, якщо провайдер налаштований.</returns>
	public bool IsProviderConfigured(Provider provider)
	{
		return externalAuthenticationProviders.IsConfigured(provider);
	}

	/// <summary>
	/// Визначає, чи спосіб входу вже підключено.
	/// </summary>
	/// <param name="provider">Провайдер для перевірки.</param>
	/// <returns><see langword="true"/>, якщо провайдер уже підключено.</returns>
	public bool IsProviderConnected(Provider provider)
	{
		return AddProviderStatus?.ConnectedProviders.HasFlag(provider) == true;
	}

	/// <summary>
	/// Визначає, чи потрібно підключити спосіб входу.
	/// </summary>
	/// <param name="provider">Провайдер для перевірки.</param>
	/// <returns><see langword="true"/>, якщо провайдер обов'язковий і ще не підключений.</returns>
	public bool IsProviderRequired(Provider provider)
	{
		return AddProviderStatus?.RequiredProviders.HasFlag(provider) == true
			&& !IsProviderConnected(provider);
	}

	/// <summary>
	/// Визначає, чи можна почати підключення провайдера.
	/// </summary>
	/// <param name="provider">Провайдер для перевірки.</param>
	/// <returns><see langword="true"/>, якщо провайдер обов'язковий і налаштований.</returns>
	public bool CanAddProvider(Provider provider)
	{
		return !IsProviderConnected(provider)
			&& IsProviderConfigured(provider)
			&& (IsProviderRequired(provider) || IsOptionalProviderFlow());
	}

	/// <summary>
	/// Повертає пояснення стану способу входу.
	/// </summary>
	/// <param name="provider">Провайдер.</param>
	/// <returns>Текст стану.</returns>
	public string GetProviderStatus(Provider provider)
	{
		if (IsProviderConnected(provider))
		{
			return localizer["ProviderConnected"].Value;
		}

		if (IsProviderRequired(provider))
		{
			return IsProviderConfigured(provider)
				? localizer["ProviderRequired"].Value
				: localizer["ProviderRequiredUnavailable"].Value;
		}

		if (IsOptionalProviderFlow())
		{
			return localizer["ProviderAvailable"].Value;
		}

		return localizer["ProviderNotRequired"].Value;
	}

	/// <summary>
	/// Завантажує auth flow за маршрутом.
	/// </summary>
	public async Task<IActionResult> OnGetAsync(Guid flowId, string? flowSecret, CancellationToken cancellationToken)
	{
		if (!string.IsNullOrWhiteSpace(flowSecret))
		{
			AuthFlow bootstrapFlow = await renewAuthFlowWorkflow.ExecuteAsync(new AuthFlowId(flowId), cancellationToken);
			if (!bootstrapFlow.Secret.Matches(flowSecret))
			{
				return NotFound();
			}

			authFlowBrowserContext.Set(bootstrapFlow);
			return RedirectToPage(new { flowId });
		}

		return await DisplayAsync(new AuthFlowId(flowId), cancellationToken);
	}

	/// <summary>
	/// Переводить поточний flow до кроку реєстрації.
	/// </summary>
	public async Task<IActionResult> OnPostStartRegistrationAsync(Guid flowId, CancellationToken cancellationToken)
	{
		AuthFlowId authFlowId = new(flowId);

		try
		{
			AuthFlow activeFlow = await GetActiveFlowAsync(authFlowId, cancellationToken);
			if (await IsServiceProjectFlowAsync(activeFlow, cancellationToken))
			{
				return RedirectToPage("/Index");
			}
			activeFlow = await ContinueAuthenticatedFlowAsync(activeFlow, cancellationToken);
			if (activeFlow.Step is not AuthenticationStep)
			{
				return RedirectToPage(new { flowId });
			}
			if (!await turnstileVerificationService.VerifyAsync(TurnstileToken, "registration", cancellationToken))
			{
				ModelState.AddModelError(nameof(TurnstileToken), localizer["TurnstileVerificationFailed"].Value);
				return await DisplayAsync(authFlowId, cancellationToken);
			}

			Nickname nickname = new(Nickname ?? string.Empty);
			AuthFlow flow = await startRegistrationWorkflow.ExecuteAsync(authFlowId, nickname, cancellationToken);
			return RedirectToPage(new { flowId = flow.Id.Value });
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(authFlowId);
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(nameof(Nickname), NicknameErrorMessageMapper.Map(exception, localizer));
		}

		return await DisplayAsync(authFlowId, cancellationToken);
	}

	/// <summary>
	/// Повертає flow до вибору способу входу.
	/// </summary>
	public async Task<IActionResult> OnPostReturnToAuthenticationAsync(Guid flowId, CancellationToken cancellationToken)
	{
		try
		{
			AuthFlow activeFlow = await GetActiveFlowAsync(new AuthFlowId(flowId), cancellationToken);
			if (await IsServiceProjectFlowAsync(activeFlow, cancellationToken))
			{
				return RedirectToPage("/Index");
			}

			AuthFlow flow = await returnToAuthenticationWorkflow.ExecuteAsync(new AuthFlowId(flowId), cancellationToken);
			return RedirectToPage(new { flowId = flow.Id.Value });
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(new AuthFlowId(flowId));
		}
	}

	/// <summary>Створює сесію після явного підтвердження авторизації.</summary>
	public async Task<IActionResult> OnPostConfirmAuthenticationAsync(Guid flowId, CancellationToken cancellationToken)
	{
		AuthFlowId authFlowId = new(flowId);

		try
		{
			AuthFlow flow = await GetActiveFlowAsync(authFlowId, cancellationToken);
			flow = await ContinueAuthenticatedFlowAsync(flow, cancellationToken);
			if (!await turnstileVerificationService.VerifyAsync(TurnstileToken, "authentication_confirmation", cancellationToken))
			{
				ModelState.AddModelError(nameof(TurnstileToken), localizer["TurnstileVerificationFailed"].Value);
				return await DisplayAsync(authFlowId, cancellationToken);
			}
			if (await RequiresTotpForConfirmationAsync(flow, cancellationToken))
			{
				await userTotpAuthentication.VerifyForAuthenticationAsync(
					GetConfirmationUserId(flow),
					TotpCode,
					cancellationToken);
			}

			Project identityProject = await GetIdentityProjectAsync(cancellationToken);
			var isIdentityProjectFlow = flow.ProjectId == identityProject.Id;
			ConfirmIdentityAuthenticationResult result = await confirmIdentityAuthenticationWorkflow.ExecuteAsync(
				flow,
				identityProject.Id,
				await HasExistingIdentitySessionAsync(),
				deferIdentityProjectCompletion: isIdentityProjectFlow,
				cancellationToken: cancellationToken);
			if (result.CreatedSession is not null)
			{
				SetSessionCookie(result.CreatedSession);
			}
			if (!result.RequiresProjectConfirmation)
			{
				authFlowBrowserContext.Clear();
			}
			return result.RequiresProjectConfirmation
				? await CompleteProjectAuthenticationAsync(flow, cancellationToken)
				: RedirectToPage("/Index");
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(authFlowId);
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return BadRequest();
		}
		catch (TotpCodeInvalidException)
		{
			ModelState.AddModelError(nameof(TotpCode), localizer["TotpCodeInvalid"].Value);
			return await DisplayAsync(authFlowId, cancellationToken);
		}
	}

	/// <summary>
	/// Завершує вже підтверджену Telegram Mini App авторизацію в браузері.
	/// </summary>
	public async Task<IActionResult> OnPostCompleteTelegramQrAuthenticationAsync(
		Guid flowId,
		CancellationToken cancellationToken)
	{
		AuthFlowId authFlowId = new(flowId);
		try
		{
			AuthFlow flow = await GetActiveFlowAsync(authFlowId, cancellationToken);
			Project identityProject = await GetIdentityProjectAsync(cancellationToken);
			if (flow.Step is not ProjectConfirmationPendingStep and not ProjectConfirmationCompletedStep)
			{
				return new StatusCodeResult(StatusCodes.Status409Conflict);
			}

			if (projectAuthenticationTestContext.HasAccess(flow))
			{
				authFlowBrowserContext.Clear();
				Response.Headers["X-Zyun-Identity-Auth-Completion-Url"] = GetProjectAuthenticationTestUri(flow).AbsoluteUri;
				return new StatusCodeResult(StatusCodes.Status204NoContent);
			}

			if (flow.ProjectId == identityProject.Id)
			{
				Uri? identityCompletionUri = await GetProjectCompletionUriAsync(flow, cancellationToken);
				if (identityCompletionUri is null)
				{
					return new StatusCodeResult(StatusCodes.Status409Conflict);
				}

				Response.Headers["X-Zyun-Identity-Auth-Completion-Url"] = identityCompletionUri.AbsoluteUri;
				return new StatusCodeResult(StatusCodes.Status204NoContent);
			}

			ConfirmIdentityAuthenticationResult result = await confirmIdentityAuthenticationWorkflow.ExecuteAsync(
				flow,
				identityProject.Id,
				await HasExistingIdentitySessionAsync(),
				allowProjectConfirmationStep: true,
				cancellationToken: cancellationToken);
			if (result.CreatedSession is not null)
			{
				SetSessionCookie(result.CreatedSession);
			}

			Uri? completionUri = await GetProjectCompletionUriAsync(flow, cancellationToken);
			if (completionUri is not null)
			{
				authFlowBrowserContext.Clear();
				Response.Headers["X-Zyun-Identity-Auth-Completion-Url"] = completionUri.AbsoluteUri;
				return new StatusCodeResult(StatusCodes.Status204NoContent);
			}

			if (result.RequiresProjectConfirmation)
			{
				return new StatusCodeResult(StatusCodes.Status202Accepted);
			}

			return new StatusCodeResult(StatusCodes.Status202Accepted);
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return StatusCode(StatusCodes.Status410Gone);
		}
	}

	/// <summary>Отримує сесію так само, як це робить API-клієнт цільового проєкта.</summary>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Сторінка з одноразовими credentials сесії.</returns>
	public async Task<IActionResult> OnPostConfirmProjectAuthenticationTestAsync(Guid flowId, CancellationToken cancellationToken)
	{
		AuthFlowId authFlowId = new(flowId);
		try
		{
			AuthFlow flow = await GetActiveFlowAsync(authFlowId, cancellationToken);
			if (!projectAuthenticationTestContext.HasAccess(flow)
				|| flow.Step is not ProjectConfirmationPendingStep)
			{
				return NotFound();
			}

			if (!projectAuthenticationTestContext.TryGetProjectSecret(flow.ProjectId, out var projectSecret))
			{
				return BadRequest();
			}

			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, projectSecret);
			SessionCredentialsDto result = await client.CreateSessionFromConfirmedAuthFlowAsync(flow.Id.Value, cancellationToken);
			projectAuthenticationTestContext.SetCredentials(flow.ProjectId, result.Id, projectSecret, result.Secret);
			TempData["project-authentication-test-project-id"] = flow.ProjectId.Value.ToString(CultureInfo.InvariantCulture);
			TempData["project-authentication-test-session-id"] = result.Id.ToString("D");
			TempData["project-authentication-test-session-secret"] = result.Secret;
			TempData["project-authentication-test-project-secret"] = projectSecret;
			projectAuthenticationTestContext.Clear();
			return RedirectToPage("/Projects/Api/Index", new { id = flow.ProjectId.Value, sessionSource = "test" });
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(authFlowId);
		}
		catch (AuthFlowInvalidTransitionException)
		{
			return BadRequest();
		}
		catch (AuthFlowUnavailableException)
		{
			return NotFound();
		}
		catch (AuthFlowSessionCreationUnavailableException)
		{
			return StatusCode(StatusCodes.Status409Conflict);
		}
		catch (ProjectAuthenticationFailedException)
		{
			return Unauthorized();
		}
	}

	/// <summary>Скасовує поточну авторизацію.</summary>
	public async Task<IActionResult> OnPostCancelAsync(Guid flowId, CancellationToken cancellationToken)
	{
		AuthFlowId authFlowId = new(flowId);

		try
		{
			AuthFlow flow = await GetActiveFlowAsync(authFlowId, cancellationToken);
			if (await IsServiceProjectFlowAsync(flow, cancellationToken))
			{
				return RedirectToPage("/Index");
			}

			await cancelAuthFlowWorkflow.ExecuteAsync(flow, cancellationToken);
			authFlowBrowserContext.Clear();
			return RedirectToPage("/Auth/Index");
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(authFlowId);
		}
	}

	/// <summary>Повторно надсилає підтвердження цільовому проєкту через RabbitMQ.</summary>
	public async Task<IActionResult> OnPostRetryProjectBrokerCompletionAsync(Guid flowId, CancellationToken cancellationToken)
	{
		try
		{
			AuthFlow flow = await GetActiveFlowAsync(new AuthFlowId(flowId), cancellationToken);
			if (flow.IsIntegrationTest)
			{
				return RedirectToPage("/Projects/Api/Index", new { id = flow.ProjectId.Value });
			}

			if (flow.Step is not ProjectConfirmationPendingStep)
			{
				return BadRequest();
			}
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
			if (project.Data.AuthCompletion.Type != ProjectAuthCompletionType.MessageBroker)
			{
				return RedirectToPage(new { flowId });
			}

			await enqueueProjectAuthenticationDeliveryWorkflow.ExecuteAsync(flow, cancellationToken);
			await authFlowDeliveryRepository.RequeueAsync(flow.Id, DateTimeOffset.UtcNow, cancellationToken);
			return RedirectToPage(new { flowId });
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(new AuthFlowId(flowId));
		}
	}

	/// <summary>
	/// Починає OAuth-автентифікацію через вибраного провайдера.
	/// </summary>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="provider">Вибраний провайдер.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Перенаправлення до OAuth-провайдера.</returns>
	public async Task<IActionResult> OnPostStartProviderAsync(
		Guid flowId,
		Provider provider,
		CancellationToken cancellationToken)
	{
		AuthFlowId authFlowId = new(flowId);

		try
		{
			AuthFlow flow = await GetActiveFlowAsync(authFlowId, cancellationToken);
			if (await IsServiceProjectFlowAsync(flow, cancellationToken))
			{
				return RedirectToPage("/Index");
			}
			flow = await ContinueAuthenticatedFlowAsync(flow, cancellationToken);

			if (flow.Step is not AuthenticationStep and not RegistrationStep and not AddProviderStep)
			{
				return BadRequest();
			}
			if (flow.Step is AddProviderStep addProviderStep)
			{
				AddProviderStatus status = await getAddProviderStatusWorkflow.ExecuteAsync(
					flow.ProjectId,
					addProviderStep.Data.UserId,
					cancellationToken);
				var isOptionalProviderFlow = status.RequiredProviders == Provider.None;
				if (status.ConnectedProviders.HasFlag(provider)
					|| (!isOptionalProviderFlow && !status.RequiredProviders.HasFlag(provider)))
				{
					return BadRequest();
				}
			}

			ExternalAuthenticationProvider externalProvider = externalAuthenticationProviders.Get(provider);
			if (!externalProvider.IsConfigured)
			{
				return NotFound();
			}

			ExternalAuthenticationRequest request = await externalAuthenticationStateService.CreateAsync(
				flow.Id.Value,
				provider,
				cancellationToken);

			return Redirect(externalProvider.CreateAuthorizationUri(request, GetCallbackUri(provider)).AbsoluteUri);
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(authFlowId);
		}
	}

	private async Task<IActionResult> DisplayAsync(AuthFlowId flowId, CancellationToken cancellationToken)
	{
		try
		{
			AuthFlow flow = await GetActiveFlowAsync(flowId, cancellationToken);
			if (await IsServiceProjectFlowAsync(flow, cancellationToken))
			{
				return RedirectToPage("/Index");
			}
			flow = await ContinueAuthenticatedFlowAsync(flow, cancellationToken);

			if (!projectAuthenticationTestContext.HasAccess(flow)
				&& flow.Step is ProjectConfirmationPendingStep
				&& await GetProjectCompletionUriAsync(flow, cancellationToken) is { } completionUri)
			{
				if (!await IsIdentityProjectFlowAsync(flow, cancellationToken))
				{
					authFlowBrowserContext.Clear();
				}
				return Redirect(completionUri.AbsoluteUri);
			}

			FlowId = flow.Id.Value;
			Step = flow.Step;
			IsServiceProjectFlow = await IsIdentityProjectFlowAsync(flow, cancellationToken);
			IsProjectAuthenticationTest = projectAuthenticationTestContext.HasAccess(flow);
			Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
			IsProjectAuthenticationBrokerCompletionEnabled = project.Data.AuthCompletion.Type == ProjectAuthCompletionType.MessageBroker;
			TelegramQrCodeValue = flow.Step is AuthenticationStep
				? AuthFlowQrCode.Create(new AuthFlowStartDto(flow.Id.Value, flow.Secret.Value))
				: null;
			AddProviderStatus = flow.Step is AddProviderStep addProviderStep
				? await getAddProviderStatusWorkflow.ExecuteAsync(
					flow.ProjectId,
					addProviderStep.Data.UserId,
					cancellationToken)
				: null;
			ConfirmationStatus = flow.Step is AuthenticationConfirmationStep
				or TelegramQrAuthenticationConfirmationStep
				or RegistrationConfirmationStep
				or AddProviderConfirmationStep
				? await getAuthFlowConfirmationStatusWorkflow.ExecuteAsync(
					flow,
					currentLanguageContext.Current,
					cancellationToken)
				: null;
			RequiresTotpCode = await RequiresTotpForConfirmationAsync(flow, cancellationToken)
				&& ConfirmationStatus is not null
				&& await userTotpAuthentication.IsEnabledAsync(GetConfirmationUserId(flow), cancellationToken);
			return Page();
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return DisplayExpired(flowId);
		}
	}

	private async Task<AuthFlow> GetActiveFlowAsync(AuthFlowId flowId, CancellationToken cancellationToken)
	{
		AuthFlow flow = await renewAuthFlowWorkflow.ExecuteAsync(flowId, cancellationToken);
		if (!authFlowBrowserContext.HasAccess(flow))
		{
			throw new AuthFlowNotFoundException();
		}

		return flow;
	}

	private async Task<IActionResult> CompleteProjectAuthenticationAsync(AuthFlow flow, CancellationToken cancellationToken)
	{
		if (projectAuthenticationTestContext.HasAccess(flow))
		{
			authFlowBrowserContext.Clear();
			return RedirectToPage("/Projects/Api/Index", new { id = flow.ProjectId.Value });
		}

		if (await GetProjectCompletionUriAsync(flow, cancellationToken) is not { } completionUri)
		{
			return RedirectToPage(new { flowId = flow.Id.Value });
		}

		if (!await IsIdentityProjectFlowAsync(flow, cancellationToken))
		{
			authFlowBrowserContext.Clear();
		}
		return Redirect(completionUri.AbsoluteUri);
	}

	private Uri GetProjectAuthenticationTestUri(AuthFlow flow)
	{
		var path = Url.Page("/Projects/Api/Index", values: new { id = flow.ProjectId.Value })
			?? throw new InvalidOperationException("Project API test page URL cannot be generated.");
		return new Uri($"{Request.Scheme}://{Request.Host}{Request.PathBase}{path}");
	}

	private async Task<Uri?> GetProjectCompletionUriAsync(AuthFlow flow, CancellationToken cancellationToken)
	{
		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		if (project.Data.AuthCompletion.Type != ProjectAuthCompletionType.Redirect)
		{
			return null;
		}

		Uri redirectUrl = project.Data.AuthCompletion.Redirect?.Url
			?? throw new InvalidOperationException("Redirect completion is not configured.");
		Dictionary<string, string?> values = new()
		{
			["flowId"] = flow.Id.Value.ToString("D"),
			["state"] = flow.State
		};
		return new Uri(QueryHelpers.AddQueryString(redirectUrl.AbsoluteUri, values));
	}

	private static UserId GetConfirmationUserId(AuthFlow flow)
	{
		return flow.Step switch
		{
			AuthenticationConfirmationStep step => step.UserId,
			TelegramQrAuthenticationConfirmationStep step => step.UserId,
			RegistrationConfirmationStep step => step.UserId,
			AddProviderConfirmationStep step => step.UserId,
			_ => throw new AuthFlowInvalidTransitionException()
		};
	}

	private async Task<bool> RequiresTotpForConfirmationAsync(AuthFlow flow, CancellationToken cancellationToken)
	{
		if (flow.Step is AddProviderConfirmationStep)
		{
			return !await IsIdentityProjectFlowAsync(flow, cancellationToken);
		}

		return flow.Step is AuthenticationConfirmationStep
			or TelegramQrAuthenticationConfirmationStep
			or RegistrationConfirmationStep;
	}

	private async Task<bool> IsServiceProjectFlowAsync(AuthFlow flow, CancellationToken cancellationToken)
	{
		if (!await HasExistingIdentitySessionAsync()
			|| flow.Step is AddProviderStep or AddProviderConfirmationStep)
		{
			return false;
		}

		return await IsIdentityProjectFlowAsync(flow, cancellationToken);
	}

	private async Task<bool> IsIdentityProjectFlowAsync(AuthFlow flow, CancellationToken cancellationToken)
	{
		Project project = await GetIdentityProjectAsync(cancellationToken);
		return flow.ProjectId == project.Id;
	}

	private bool IsOptionalProviderFlow()
	{
		return Step is AddProviderStep && AddProviderStatus?.RequiredProviders == Provider.None;
	}

	private Task<Project> GetIdentityProjectAsync(CancellationToken cancellationToken)
	{
		return projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
			cancellationToken);
	}

	private async Task<AuthFlow> ContinueAuthenticatedFlowAsync(AuthFlow flow, CancellationToken cancellationToken)
	{
		if (!await HasExistingIdentitySessionAsync() || flow.Step is not AuthenticationStep)
		{
			return flow;
		}

		var sessionIdValue = User.FindFirst(AuthenticationClaimNames.SessionId)?.Value;
		if (!Guid.TryParse(sessionIdValue, out Guid sessionId))
		{
			return flow;
		}

		return await continueAuthenticatedAuthFlowWorkflow.ExecuteAsync(
			flow,
			new SessionId(sessionId),
			cancellationToken);
	}

	private async Task<bool> HasExistingIdentitySessionAsync()
	{
		if (User.Identity?.IsAuthenticated == true)
		{
			return true;
		}

		AuthenticateResult result = await authenticationService.AuthenticateAsync(HttpContext, AuthenticationDefaults.Scheme);
		if (!result.Succeeded || result.Principal is null)
		{
			return false;
		}

		HttpContext.User = result.Principal;
		return true;
	}

	private PageResult DisplayExpired(AuthFlowId flowId)
	{
		FlowId = flowId.Value;
		Step = new ExpiredStep();
		Response.StatusCode = StatusCodes.Status410Gone;
		return Page();
	}

	private void SetSessionCookie(IdentitySessionCredentials session)
	{
		SessionAuthenticationCookie.Set(Response, session.SessionId.Value, session.Secret);
	}

	private Uri GetCallbackUri(Provider provider)
	{
		var callbackUrl = Url.Page(
			"/Auth/Callback/Index",
			pageHandler: null,
			values: new { providerName = provider.ToString().ToLowerInvariant() },
			protocol: Request.Scheme,
			host: Request.Host.Value,
			fragment: null);

		return new Uri(callbackUrl ?? throw new InvalidOperationException("OAuth callback URL cannot be generated."));
	}
}
