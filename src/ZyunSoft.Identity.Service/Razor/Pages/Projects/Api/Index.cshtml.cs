using System.Globalization;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.ApiClient;
using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.ApiClient.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.Localization.CurrentLanguage;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Projects.Resources;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest;
using ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.ProjectManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Projects.Api;

/// <summary>Надає окремий екран для перевірки інтеграції API проєкта.</summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme, Policy = AuthorizationPolicies.ManageProjects)]
public sealed class IndexModel(
	ProjectManagementWorkflow projectManagementWorkflow,
	ClientIpAddressService clientIpAddressService,
	ProjectAuthenticationTestContext projectAuthenticationTestContext,
	ProjectApiTestClientFactory projectApiTestClientFactory,
	CurrentLanguageContext currentLanguageContext,
	IStringLocalizer<ProjectsResource> localizer) : PageModel
{
	/// <summary>Дія збереження credentials проєкта.</summary>
	public const string SaveProjectAction = "save-project";

	/// <summary>Дія збереження credentials сесії.</summary>
	public const string SaveSessionAction = "save-session";

	/// <summary>Дія перевірки коду двоетапної автентифікації.</summary>
	public const string VerifyTwoFactorAction = "verify-two-factor";

	/// <summary>Дія завершення сесії.</summary>
	public const string LogoutAction = "logout";

	/// <summary>Дія пошуку користувача за способом входу.</summary>
	public const string FindUserByProviderAction = "user-by-provider";

	/// <summary>Дія пошуку користувача за нікнеймом.</summary>
	public const string FindUserByNicknameAction = "user-by-nickname";

	/// <summary>Дія пошуку користувача за зовнішнім ідентифікатором.</summary>
	public const string FindUserByExternalIdAction = "user-by-id";

	/// <summary>Дія перевірки існування користувачів.</summary>
	public const string CheckUserExistenceAction = "user-existence";

	/// <summary>Дія перевірки існування сесій.</summary>
	public const string CheckSessionExistenceAction = "session-existence";

	/// <summary>Дія створення запиту авторизації для користувача.</summary>
	public const string CreateUserRequestByExternalIdAction = "user-request-by-id";

	/// <summary>Внутрішній ідентифікатор проєкта з маршруту.</summary>
	[BindProperty(SupportsGet = true)]
	public long Id { get; set; }

	/// <summary>Джерело credentials сесії для API-перевірок.</summary>
	[BindProperty(SupportsGet = true)]
	public string SessionSource { get; set; } = ManualSessionSource;

	/// <summary>Проєкт, для якого виконується перевірка.</summary>
	public Project? Project { get; private set; }

	/// <summary>Поточна мова відображення назв проєктів.</summary>
	public Language Language => currentLanguageContext.Current;

	/// <summary>Секрет проєкта, який вводить власник.</summary>
	[BindProperty]
	public string? ProjectSecret { get; set; }

	/// <summary>Ідентифікатор сесії для сесійних API-викликів.</summary>
	[BindProperty]
	public string? SessionId { get; set; }

	/// <summary>Секрет сесії для сесійних API-викликів.</summary>
	[BindProperty]
	public string? SessionSecret { get; set; }

	/// <summary>Код двоетапної автентифікації для перевірки сесії.</summary>
	[BindProperty]
	public string? TwoFactorCode { get; set; }

	/// <summary>Спосіб входу для пошуку користувача.</summary>
	[BindProperty]
	public long Provider { get; set; } = 1;

	/// <summary>Ідентифікатор користувача у вибраному способі входу.</summary>
	[BindProperty]
	public string? ProviderId { get; set; }

	/// <summary>Зовнішній UUID користувача для пошуку.</summary>
	[BindProperty]
	public string? UserExternalId { get; set; }

	/// <summary>Список зовнішніх UUID користувачів для перевірки існування.</summary>
	[BindProperty]
	public string? UserExternalIds { get; set; }

	/// <summary>Список UUID сесій поточного проєкта для перевірки існування.</summary>
	[BindProperty]
	public string? SessionIds { get; set; }

	/// <summary>Ім’я користувача.</summary>
	[BindProperty]
	public string? Nickname { get; set; }

	/// <summary>Зовнішній UUID користувача.</summary>
	[BindProperty]
	public string? UserRequestExternalId { get; set; }

	/// <summary>Auth flow, для якого потрібно створити сесію проєкта.</summary>
	[BindProperty]
	public string? AuthFlowId { get; set; }

	/// <summary>Останній auth flow тесту, що очікує підтвердження користувачем.</summary>
	public Guid? PendingAuthFlowId { get; private set; }

	/// <summary>Результат останньої виконаної API-перевірки.</summary>
	public string? ApiTestMessage { get; private set; }

	/// <summary>Позначає, що результат API-перевірки є помилкою.</summary>
	public bool IsApiTestError { get; private set; }

	/// <summary>Структурований preview запиту та відповіді для перегляду в інтерфейсі.</summary>
	public ApiTestPreview? ApiTestPreview { get; private set; }

	/// <summary>Визначає, чи має проєкт збережену тестову сесію.</summary>
	public bool HasTestSession { get; private set; }

	/// <summary>Визначає, чи обрано збережену тестову сесію.</summary>
	public bool IsUsingTestSession => string.Equals(SessionSource, TestSessionSource, StringComparison.Ordinal);

	/// <summary>Користувач, якому належить вказана сесія.</summary>
	public UserDto? SessionUser { get; private set; }

	/// <summary>Визначає, чи увімкнено двоетапну перевірку для сесії.</summary>
	public bool? IsSessionTwoFactorAuthenticationEnabled { get; private set; }

	/// <summary>Підключені способи входу власника активної сесії.</summary>
	public IReadOnlyCollection<string> SessionUserProviders => SessionUser is null
		? []
		: [.. SessionUser.ExternalAccounts
			.Select(account => GetProviderName(account.Provider))
			.Distinct()];

	/// <summary>Помилка автоматичної перевірки credentials сесії.</summary>
	public string? SessionInspectionError { get; private set; }

	/// <summary>Відображає сторінку перевірки API.</summary>
	public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
	{
		return await LoadProjectAsync(cancellationToken) ? Page() : NotFound();
	}

	/// <summary>Створює реальний запит авторизації для перевірки інтеграції.</summary>
	public async Task<IActionResult> OnPostStartAuthenticationAsync(CancellationToken cancellationToken)
	{
		try
		{
			if (!await LoadProjectAsync(cancellationToken))
			{
				return NotFound();
			}

			Project project = Project ?? throw new InvalidOperationException("Проєкт не завантажено.");
			RestoreStoredCredentials(project);

			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				ModelState.AddModelError(string.Empty, localizer["ApiTestProjectSecretRequired"]);
				return Page();
			}

			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			AuthFlowStartDto flow = await client.StartAuthFlowAsync(
				clientIpAddressService.GetCurrentIpAddress().ToString(),
				AuthFlow.CreateIntegrationTestState(),
				cancellationToken);
			RegisterProjectAuthenticationTestFlow(project, flow, saveForSessionCreation: true);
			return Redirect(client.CreateAuthFlowUri(flow).AbsoluteUri);
		}
		catch (ProjectAuthenticationFailedException)
		{
			ModelState.AddModelError(string.Empty, localizer["ApiTestProjectAuthenticationFailed"]);
			return Page();
		}
		catch (IdentityApiException exception)
		{
			ModelState.AddModelError(string.Empty, localizer["ApiTestRequestFailed", (int)(exception.StatusCode ?? HttpStatusCode.InternalServerError)]);
			return Page();
		}
		catch (HttpRequestException)
		{
			ModelState.AddModelError(string.Empty, localizer["ApiTestRequestFailed", StatusCodes.Status502BadGateway]);
			return Page();
		}
	}

	/// <summary>Створює сесію з уже підтвердженого auth flow і зберігає її для наступних API-перевірок.</summary>
	public async Task<IActionResult> OnPostCreateSessionAsync(CancellationToken cancellationToken)
	{
		apiTestAction = "create-session";
		try
		{
			if (!await LoadProjectAsync(cancellationToken))
			{
				return NotFound();
			}

			Project project = Project ?? throw new InvalidOperationException("Проєкт не завантажено.");
			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				SetApiTestResult(localizer["ApiTestProjectSecretRequired"], true);
				return Page();
			}

			var flowIdValue = AuthFlowId ?? PendingAuthFlowId?.ToString("D") ?? string.Empty;
			if (!Guid.TryParse(flowIdValue, out Guid flowId))
			{
				SetApiTestResult(localizer["ApiTestAuthFlowIdInvalid"], true);
				return Page();
			}

			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			SessionCredentialsDto session = await client.CreateSessionFromConfirmedAuthFlowAsync(flowId, cancellationToken);
			projectAuthenticationTestContext.SetUserRequestSessionCredentials(project.Id, session.Id, ProjectSecret, session.Secret);
			projectAuthenticationTestContext.ClearPendingAuthFlow(project.Id);
			SetApiTestResult(
				localizer["ApiTestUserRequestSessionReceived"],
				response: new { SessionId = session.Id, Secret = "[приховано]" },
				responseDtoName: nameof(SessionCredentialsDto));
			PendingAuthFlowId = null;
			AuthFlowId = null;
		}
		catch (AuthFlowUnavailableException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestAuthFlowUnavailable"]);
		}
		catch (AuthFlowSessionCreationUnavailableException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestAuthFlowNotConfirmed"]);
		}
		catch (ProjectAuthenticationFailedException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestProjectAuthenticationFailed"]);
		}
		catch (IdentityApiException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestRequestFailed", (int?)exception.StatusCode ?? StatusCodes.Status502BadGateway]);
		}

		return Page();
	}

	/// <summary>Виконує вибраний API-метод з указаними вручну даними проєкта та сесії.</summary>
	public async Task<IActionResult> OnPostExecuteApiTestAsync(string action, CancellationToken cancellationToken)
	{
		apiTestAction = action;
		try
		{
			if (!await LoadProjectAsync(cancellationToken))
			{
				return NotFound();
			}

			Project project = Project ?? throw new InvalidOperationException("Проєкт не завантажено.");
			RestoreStoredCredentials(project);

			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				SetApiTestResult(localizer["ApiTestProjectSecretRequired"], true);
				return Page();
			}

			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			SessionCredentialsDto? session = CreateSessionCredentials(SessionId, SessionSecret);
			if (action is SaveSessionAction or VerifyTwoFactorAction or LogoutAction && session is null)
			{
				SetApiTestResult(localizer["ApiTestSessionCredentialsRequired"], true);
				return Page();
			}

			switch (action)
			{
				case SaveProjectAction:
					projectAuthenticationTestContext.SetProjectSecret(project.Id, ProjectSecret);
					return RedirectToPage(new { id = Id, sessionSource = ManualSessionSource });
				case SaveSessionAction:
					projectAuthenticationTestContext.SetCredentials(project.Id, session!.Id, ProjectSecret, SessionSecret!);
					return RedirectToPage(new { id = Id, sessionSource = TestSessionSource });
				case VerifyTwoFactorAction:
					if (string.IsNullOrWhiteSpace(TwoFactorCode))
					{
						SetApiTestResult(localizer["ApiTestTotpCodeRequired"], true);
						return Page();
					}

					await client.VerifySessionTwoFactorAuthenticationAsync(session!, TwoFactorCode, cancellationToken);
					SetApiTestResult(
						localizer["ApiTestTotpVerified"],
						response: new { SessionId = session!.Id, TwoFactorAuthenticationCodeVerified = true },
						responseDtoName: "VerifySessionTwoFactorAuthenticationResponse");
					break;
				case LogoutAction:
					await client.LogoutAsync(session!, cancellationToken);
					if (projectAuthenticationTestContext.TryGetCredentials(project.Id, out TestSessionCredentials? testCredentials)
						&& testCredentials?.SessionId == session!.Id.ToString("D"))
					{
						projectAuthenticationTestContext.ClearCredentials(project.Id);
						ClearTestSessionTempData();
					}

					return RedirectToPage(new { id = Id, sessionSource = ManualSessionSource });
				case FindUserByProviderAction:
					if (string.IsNullOrWhiteSpace(ProviderId))
					{
						SetApiTestResult(localizer["ApiTestProviderIdRequired"], true);
						return Page();
					}

					UserDto? providerUser = await client.FindUserByProviderAsync(Provider, ProviderId, cancellationToken);
					SetApiTestResult(
						providerUser is null ? localizer["ApiTestUserNotFound"] : localizer["ApiTestUserFound", providerUser.Nickname],
						responseReceived: true,
						response: providerUser is null ? null : CreateUserPreview(providerUser),
						responseDtoName: nameof(UserDto));
					break;
				case FindUserByNicknameAction:
					if (string.IsNullOrWhiteSpace(Nickname))
					{
						SetApiTestResult(localizer["ApiTestUserNicknameRequired"], true);
						return Page();
					}

					UserDto? userByNickname = await client.FindUserByNicknameAsync(
						Nickname,
						cancellationToken);

					SetApiTestResult(
						userByNickname is null
							? localizer["ApiTestUserNotFound"]
							: localizer["ApiTestUserFound", userByNickname.Nickname],
						responseReceived: true,
						response: userByNickname is null ? null : CreateUserPreview(userByNickname),
						responseDtoName: nameof(UserDto));
					break;
				case FindUserByExternalIdAction:
					if (!Guid.TryParse(UserExternalId, out Guid userExternalId))
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdInvalid"], true);
						return Page();
					}

					UserDto? userByExternalId = await client.FindUserByExternalIdAsync(userExternalId, cancellationToken);
					SetApiTestResult(
						userByExternalId is null ? localizer["ApiTestUserNotFound"] : localizer["ApiTestUserFound", userByExternalId.Nickname],
						responseReceived: true,
						response: userByExternalId is null ? null : CreateUserPreview(userByExternalId),
						responseDtoName: nameof(UserDto));
					break;
				case CheckUserExistenceAction:
					if (string.IsNullOrWhiteSpace(UserExternalIds))
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdsRequired"], true);
						return Page();
					}

					if (SplitUuids(UserExternalIds).Length > 500)
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdsLimit"], true);
						return Page();
					}

					Guid[] externalIds = ParseUuids(UserExternalIds);
					IReadOnlySet<Guid> existingExternalIds = await client.FindExistingUserExternalIdsAsync(externalIds, cancellationToken);
					SetApiTestResult(localizer["ApiTestUserExistenceResult", existingExternalIds.Count, externalIds.Length - existingExternalIds.Count], response: new
					{
						RequestedExternalIds = externalIds,
						ExistingExternalIds = existingExternalIds.Order(),
						MissingExternalIds = externalIds.Except(existingExternalIds).Order()
					}, responseDtoName: nameof(UserExistenceDto));
					break;
				case CheckSessionExistenceAction:
					if (string.IsNullOrWhiteSpace(SessionIds))
					{
						SetApiTestResult(localizer["ApiTestSessionIdsRequired"], true);
						return Page();
					}

					if (SplitUuids(SessionIds).Length > 500)
					{
						SetApiTestResult(localizer["ApiTestSessionIdsLimit"], true);
						return Page();
					}

					Guid[] sessionIds = ParseUuids(SessionIds);
					IReadOnlySet<Guid> existingSessionIds = await client.FindExistingSessionIdsAsync(sessionIds, cancellationToken);
					SetApiTestResult(localizer["ApiTestSessionExistenceResult", existingSessionIds.Count, sessionIds.Length - existingSessionIds.Count], response: new
					{
						RequestedSessionIds = sessionIds,
						ExistingSessionIds = existingSessionIds.Order(),
						MissingSessionIds = sessionIds.Except(existingSessionIds).Order()
					}, responseDtoName: nameof(SessionExistenceDto));
					break;
				case CreateUserRequestByExternalIdAction:
					if (!Guid.TryParse(UserRequestExternalId, out Guid requestUserExternalId))
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdInvalid"], true);
						return Page();
					}

					AuthFlowStartDto flowByExternalId = await client.StartUserAuthorizationRequestByExternalIdAsync(
						requestUserExternalId,
						clientIpAddressService.GetCurrentIpAddress().ToString(),
						AuthFlow.CreateIntegrationTestState(),
						cancellationToken);
					RegisterProjectAuthenticationTestFlow(project, flowByExternalId, saveForSessionCreation: true);
					SetApiTestResult(localizer["ApiTestUserRequestCreated", flowByExternalId.FlowId], response: CreateAuthFlowPreview(flowByExternalId), responseDtoName: nameof(AuthFlowStartDto));
					break;
				default:
					return BadRequest();
			}

			return Page();
		}
		catch (TwoFactorAuthenticationCodeInvalidException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestTotpCodeInvalid"]);
		}
		catch (TwoFactorAuthenticationNotEnabledException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestTotpNotEnabled"]);
		}
		catch (SessionUnavailableException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestSessionUnavailable"]);
		}
		catch (SessionExistenceRequestInvalidException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestSessionIdsInvalid"]);
		}
		catch (ProjectAuthenticationFailedException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestProjectAuthenticationFailed"]);
		}
		catch (UserAuthorizationRequestClientIpAddressInvalidException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestClientIpAddressInvalid"]);
		}
		catch (UserNicknameEmptyException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestNicknameRequired"]);
		}
		catch (UserNicknameTooShortException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestNicknameTooShort"]);
		}
		catch (UserNicknameTooLongException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestNicknameTooLong"]);
		}
		catch (UserNicknameInvalidCharactersException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestNicknameInvalidCharacters"]);
		}
		catch (UserAuthorizationRequestTargetUnavailableException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestTargetUnavailable"]);
		}
		catch (UserAuthorizationRequestProjectUnavailableException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestProjectUnavailable"]);
		}
		catch (UserAuthorizationRequestInvalidException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestInvalid"]);
		}
		catch (UserProviderInvalidException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestProviderInvalid"]);
		}
		catch (IdentityApiException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestRequestFailed", (int?)exception.StatusCode ?? StatusCodes.Status502BadGateway]);
		}
		catch (HttpRequestException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestRequestFailed", StatusCodes.Status502BadGateway]);
		}
		catch (ArgumentException exception)
		{
			SetApiTestExceptionResult(exception, action switch
			{
				"user-existence" => localizer["ApiTestUserExternalIdsInvalid"],
				"session-existence" => localizer["ApiTestSessionIdsInvalid"],
				"user-by-provider" => localizer["ApiTestProviderIdRequired"],
				"user-by-nickname" => localizer["ApiTestNicknameRequired"],
				"user-by-id" or "user-request-by-id" => localizer["ApiTestUserExternalIdInvalid"],
				"verify-two-factor" => localizer["ApiTestTotpCodeRequired"],
				_ => localizer["ApiTestSessionCredentialsRequired"]
			});
		}

		return Page();
	}

	private async Task<bool> LoadProjectAsync(CancellationToken cancellationToken)
	{
		try
		{
			Project = await projectManagementWorkflow.GetOwnAsync(
				User.GetRequiredUserId(),
				new ProjectId(Id),
				cancellationToken);
		}
		catch (ProjectNotFoundException)
		{
			Project = null;
		}

		if (HttpMethods.IsGet(Request.Method)
			&& Project is not null
			&& projectAuthenticationTestContext.TryGetCredentials(Project.Id, out TestSessionCredentials? credentials)
			&& credentials is not null)
		{
			HasTestSession = true;
			// Збережена тестова сесія — типовий контекст, але явний вибір ручного
			// режиму має дати можливість переглянути та замінити credentials.
			if (!Request.Query.ContainsKey("sessionSource"))
			{
				SessionSource = TestSessionSource;
			}

			ProjectSecret = credentials.ProjectSecret;
			SessionId = credentials.SessionId;
			SessionSecret = credentials.SessionSecret;
		}

		else if (HttpMethods.IsGet(Request.Method)
			&& Project is not null
			&& (TempData["project-authentication-test-project-id"] as string) == Project.Id.Value.ToString(CultureInfo.InvariantCulture)
			&& TempData["project-authentication-test-session-id"] is string sessionId
			&& TempData["project-authentication-test-session-secret"] is string sessionSecret
			&& TempData["project-authentication-test-project-secret"] is string projectSecret)
		{
			HasTestSession = true;
			SessionSource = TestSessionSource;
			SessionId = sessionId;
			SessionSecret = sessionSecret;
			ProjectSecret = projectSecret;
		}

		if (Project is not null && projectAuthenticationTestContext.TryGetPendingAuthFlow(Project.Id, out Guid pendingAuthFlowId))
		{
			PendingAuthFlowId = pendingAuthFlowId;
			AuthFlowId ??= pendingAuthFlowId.ToString("D");
		}

		if (HttpMethods.IsGet(Request.Method)
			&& Project is not null
			&& string.IsNullOrWhiteSpace(ProjectSecret)
			&& projectAuthenticationTestContext.TryGetProjectSecret(Project.Id, out var savedProjectSecret))
		{
			ProjectSecret = savedProjectSecret;
		}

		if (Project is not null)
		{
			await RefreshSessionStateAsync(Project, cancellationToken);
		}

		return Project is not null;
	}

	private void RestoreStoredCredentials(Project project)
	{
		if (!projectAuthenticationTestContext.TryGetCredentials(
				project.Id,
				out TestSessionCredentials? credentials)
			|| credentials is null)
		{
			return;
		}

		HasTestSession = true;
		if (string.IsNullOrWhiteSpace(ProjectSecret))
		{
			ProjectSecret = credentials.ProjectSecret;
		}

		if (string.IsNullOrWhiteSpace(SessionId))
		{
			SessionId = credentials.SessionId;
		}

		if (string.IsNullOrWhiteSpace(SessionSecret))
		{
			SessionSecret = credentials.SessionSecret;
		}
	}

	private async Task RefreshSessionStateAsync(Project project, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(ProjectSecret))
		{
			return;
		}

		SessionCredentialsDto? session;
		try
		{
			session = CreateSessionCredentials(SessionId, SessionSecret);
		}
		catch (ArgumentException)
		{
			SessionInspectionError = localizer["ApiTestSessionCredentialsRequired"];
			return;
		}

		if (session is null)
		{
			return;
		}

		try
		{
			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			Task<UserDto> userTask = client.GetUserBySessionAsync(session, cancellationToken);
			Task<bool> twoFactorTask = client.IsSessionTwoFactorAuthenticationEnabledAsync(session, cancellationToken);
			await Task.WhenAll(userTask, twoFactorTask);
			SessionUser = await userTask;
			IsSessionTwoFactorAuthenticationEnabled = await twoFactorTask;
		}
		catch (SessionUnavailableException)
		{
			SessionInspectionError = localizer["ApiTestSessionUnavailable"];
		}
		catch (ProjectAuthenticationFailedException)
		{
			SessionInspectionError = localizer["ApiTestProjectAuthenticationFailed"];
		}
		catch (IdentityApiException exception)
		{
			SessionInspectionError = localizer["ApiTestRequestFailed", (int?)exception.StatusCode ?? StatusCodes.Status502BadGateway];
		}
		catch (HttpRequestException)
		{
			SessionInspectionError = localizer["ApiTestRequestFailed", StatusCodes.Status502BadGateway];
		}
	}

	private static SessionCredentialsDto? CreateSessionCredentials(string? sessionId, string? sessionSecret)
	{
		if (string.IsNullOrWhiteSpace(sessionId) && string.IsNullOrWhiteSpace(sessionSecret))
		{
			return null;
		}

		if (!Guid.TryParse(sessionId, out Guid parsedSessionId) || string.IsNullOrWhiteSpace(sessionSecret))
		{
			throw new ArgumentException("Дані сесії нечинні.");
		}

		return new(parsedSessionId, sessionSecret);
	}

	private static Guid[] ParseUuids(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("Ідентифікатори не вказано.");
		}

		Guid[] externalIds = [.. SplitUuids(value)
			.Select(value => Guid.TryParse(value, out Guid externalId)
				? externalId
				: throw new ArgumentException("Ідентифікатор нечинний."))
			.Distinct()];
		if (externalIds.Length is 0 or > 500)
		{
			throw new ArgumentException("Кількість ідентифікаторів нечинна.");
		}

		return externalIds;
	}

	private static string[] SplitUuids(string value)
	{
		return value.Split([' ', '\t', '\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
	}

	private void SetApiTestResult(
		string message,
		bool isError = false,
		bool responseReceived = false,
		object? response = null,
		string? responseDtoName = null,
		Exception? exception = null)
	{
		ApiTestMessage = message;
		IsApiTestError = isError;
		ApiTestRequestPreview request = CreateApiTestRequestPreview();
		ApiTestPreview = new(SerializePreview(new
		{
			Credentials = new
			{
				Project = new
				{
					ExternalId = Project?.Data.ExternalId.Value,
					SecretProvided = !string.IsNullOrWhiteSpace(ProjectSecret)
				},
				Session = request.SessionId is null
					? null
					: new
					{
						Id = request.SessionId,
						SecretProvided = !string.IsNullOrWhiteSpace(SessionSecret)
					}
			},
			Request = new
			{
				request.ClientMethod,
				request.ApiRoute,
				Parameters = new
				{
					request.Payload,
					request.PayloadType,
					request.SessionId
				},
				request.Headers
			},
			Response = response is null && !responseReceived
				? null
				: new
				{
					Type = responseDtoName ?? response?.GetType().Name ?? "null",
					Status = response is null ? "NotFound" : "Success",
					Data = response
				},
			Error = exception is null
				? isError
					? new
					{
						Handled = true,
						Type = "ValidationError",
						Data = (object)new { Message = message }
					}
					: null
				: new
				{
					Handled = true,
					Type = exception.GetType().Name,
					Data = CreateExceptionPreview(exception)
				}
		}));
	}

	private void SetApiTestExceptionResult(Exception exception, string message)
	{
		SetApiTestResult(message, true, exception: exception);
	}

	private ApiTestRequestPreview CreateApiTestRequestPreview()
	{
		return apiTestAction switch
		{
			"user-by-provider" => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByProviderAsync),
				$"/api/users/providers/{Provider}/{Uri.EscapeDataString(ProviderId ?? string.Empty)}",
				false,
				new { Provider, ProviderId },
				"ProviderIdentity"),
			"user-by-nickname" => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByNicknameAsync),
				$"/api/users/by-nickname/{Uri.EscapeDataString(Nickname ?? string.Empty)}",
				false,
				new { Nickname },
				"string"),
			"user-by-id" => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByExternalIdAsync),
				$"/api/users/{UserExternalId}",
				false,
				new { ExternalId = UserExternalId },
				"Guid"),
			"user-existence" => CreateApiRequestPreview(
				nameof(IdentityClient.FindExistingUserExternalIdsAsync),
				"/api/users/existence",
				false,
				new { ExternalIds = SplitUuids(UserExternalIds ?? string.Empty) },
				nameof(UserExistenceRequestDto)),
			"session-existence" => CreateApiRequestPreview(
				nameof(IdentityClient.FindExistingSessionIdsAsync),
				"/api/sessions/existence",
				false,
				new { SessionIds = SplitUuids(SessionIds ?? string.Empty) },
				nameof(SessionExistenceRequestDto)),
			"user-request-by-id" => CreateApiRequestPreview(
				nameof(IdentityClient.StartUserAuthorizationRequestByExternalIdAsync),
				"/api/auth-flows/user-requests/by-user-id",
				false,
				new StartUserAuthorizationRequestByExternalIdDto(Guid.TryParse(UserRequestExternalId, out Guid userExternalId) ? userExternalId : Guid.Empty, clientIpAddressService.GetCurrentIpAddress().ToString(), Guid.NewGuid().ToString("N"))),
			"create-session" => CreateApiRequestPreview(
				nameof(IdentityClient.CreateSessionFromConfirmedAuthFlowAsync),
				$"/api/auth-flows/{AuthFlowId}/session",
				false,
				new { FlowId = AuthFlowId },
				"Guid"),
			"verify-two-factor" => CreateApiRequestPreview(
				nameof(IdentityClient.VerifySessionTwoFactorAuthenticationAsync),
				$"/api/sessions/{SessionId}/two-factor-authentication/verify",
				true,
				new VerifySessionTwoFactorAuthenticationRequestDto(TwoFactorCode)),
			"logout" => CreateApiRequestPreview(nameof(IdentityClient.LogoutAsync), $"/api/sessions/{SessionId}", true),
			_ => CreateApiRequestPreview("Unknown", string.Empty, false)
		};
	}

	private ApiTestRequestPreview CreateApiRequestPreview(
		string clientMethod,
		string apiRoute,
		bool requiresSession,
		object? payload = null,
		string? payloadType = null)
	{
		Dictionary<string, string> headers = new(StringComparer.Ordinal)
		{
			[ProjectAuthenticationHeaderNames.ProjectExternalId] = Project?.Data.ExternalId.Value.ToString("D") ?? string.Empty,
			[ProjectAuthenticationHeaderNames.ProjectSecret] = DescribeSecretPresence(ProjectSecret)
		};
		if (requiresSession)
		{
			headers[SessionAuthenticationHeaderNames.SessionSecret] = DescribeSecretPresence(SessionSecret);
		}

		return new(
			clientMethod,
			apiRoute,
			headers,
			requiresSession ? SessionId : null,
			payload,
			payloadType);
	}

	private static string SerializePreview(object value)
	{
		return JsonSerializer.Serialize(value, JsonSerializerOptions);
	}

	private static void AppendPreviewFields(JsonElement element, string name, ICollection<ApiTestPreviewField> fields)
	{
		switch (element.ValueKind)
		{
			case JsonValueKind.Object:
				foreach (JsonProperty property in element.EnumerateObject())
				{
					AppendPreviewFields(property.Value, CombinePreviewFieldName(name, property.Name), fields);
				}

				break;
			case JsonValueKind.Array:
				var index = 0;
				foreach (JsonElement item in element.EnumerateArray())
				{
					AppendPreviewFields(item, $"{name}[{index++}]", fields);
				}

				if (index == 0)
				{
					fields.Add(new(name, "[]"));
				}

				break;
			case JsonValueKind.Null:
				fields.Add(new(name, "null"));
				break;
			case JsonValueKind.Undefined:
				break;
			case JsonValueKind.String:
			case JsonValueKind.Number:
			case JsonValueKind.True:
			case JsonValueKind.False:
				fields.Add(new(name, element.ToString()));
				break;
			default:
				fields.Add(new(name, element.ToString()));
				break;
		}
	}

	private static string CombinePreviewFieldName(string parent, string child)
	{
		return string.IsNullOrEmpty(parent) ? child : $"{parent}.{child}";
	}

	private static object CreateExceptionPreview(Exception exception)
	{
		return exception is IdentityApiException identityApiException
			? new
			{
				Exception = identityApiException.GetType().Name,
				StatusCode = (int?)identityApiException.StatusCode,
				identityApiException.Message
			}
			: new
			{
				Exception = exception.GetType().Name,
				exception.Message
			};
	}

	private static string DescribeSecretPresence(string? value)
	{
		return string.IsNullOrWhiteSpace(value) ? "not provided" : "provided";
	}

	private static object CreateUserPreview(UserDto user)
	{
		return new
		{
			user.Id,
			user.ExternalId,
			user.Nickname,
			ExternalAccounts = user.ExternalAccounts.Select(account => new
			{
				Provider = GetProviderName(account.Provider),
				account.ProviderId
			})
		};
	}

	private static object CreateAuthFlowPreview(AuthFlowStartDto flow)
	{
		return new
		{
			flow.FlowId,
			AuthorizationUrlAvailable = !string.IsNullOrWhiteSpace(flow.AuthorizationUrl),
			AuthorizationUrlIncluded = false,
			SecretIncluded = false
		};
	}

	private static string GetProviderName(long provider)
	{
		return provider switch
		{
			1 => "Discord",
			2 => "Telegram",
			4 => "Google",
			_ => provider.ToString(CultureInfo.InvariantCulture)
		};
	}

	private void RegisterProjectAuthenticationTestFlow(Project project, AuthFlowStartDto flow, bool saveForSessionCreation = false)
	{
		if (string.IsNullOrWhiteSpace(ProjectSecret))
		{
			return;
		}

		projectAuthenticationTestContext.Set(flow.FlowId, project.Id);
		projectAuthenticationTestContext.SetProjectSecret(project.Id, ProjectSecret);
		if (saveForSessionCreation)
		{
			projectAuthenticationTestContext.SetPendingAuthFlow(project.Id, flow.FlowId, ProjectSecret);
			PendingAuthFlowId = flow.FlowId;
			AuthFlowId = flow.FlowId.ToString("D");
		}
	}

	private void ClearTestSessionTempData()
	{
		_ = TempData.Remove("project-authentication-test-project-id");
		_ = TempData.Remove("project-authentication-test-session-id");
		_ = TempData.Remove("project-authentication-test-session-secret");
		_ = TempData.Remove("project-authentication-test-project-secret");
	}

	private const string ManualSessionSource = "manual";
	private const string TestSessionSource = "test";
	private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web)
	{
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
		WriteIndented = true
	};
	private string? apiTestAction;
}

/// <summary>JSON-результат API-перевірки.</summary>
public sealed record ApiTestPreview(string Json);

/// <summary>Параметри HTTP-запиту API-перевірки.</summary>
public sealed record ApiTestRequestPreview(
	string ClientMethod,
	string ApiRoute,
	IReadOnlyDictionary<string, string> Headers,
	string? SessionId,
	object? Payload,
	string? PayloadType);

/// <summary>Одне поле структурованого preview.</summary>
public sealed record ApiTestPreviewField(string Name, string Value);
