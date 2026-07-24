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

	/// <summary>Ім’я користувача для адресного запиту авторизації.</summary>
	[BindProperty]
	public string? Nickname { get; set; }

	/// <summary>Зовнішній UUID користувача для адресного запиту авторизації.</summary>
	[BindProperty]
	public string? UserRequestExternalId { get; set; }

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

	/// <summary>Зрозумілий опис прав власника активної сесії.</summary>
	public string SessionUserPermissionsDescription => SessionUser?.Permissions switch
	{
		null or 0 => localizer["ApiTestStandardUser"],
		1 => localizer["ApiTestCanManageProjects"],
		long permissions => localizer["ApiTestAdditionalPermissions", permissions]
	};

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

			ApplyTestSessionCredentials(project);
			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				ModelState.AddModelError(string.Empty, localizer["ApiTestProjectSecretRequired"]);
				return Page();
			}

			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			AuthFlowStartDto flow = await client.StartAuthFlowAsync(
				clientIpAddressService.GetCurrentIpAddress().ToString(),
				cancellationToken);
			projectAuthenticationTestContext.Set(flow.FlowId, project.Id);
			projectAuthenticationTestContext.SetProjectSecret(project.Id, ProjectSecret);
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
			ApplyTestSessionCredentials(project);
			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				SetApiTestResult(localizer["ApiTestProjectSecretRequired"], true);
				return Page();
			}

			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			SessionCredentialsDto? session = CreateSessionCredentials(SessionId, SessionSecret);
			if (action is "save-session" or "verify-two-factor" or "logout" && session is null)
			{
				SetApiTestResult(localizer["ApiTestSessionCredentialsRequired"], true);
				return Page();
			}

			switch (action)
			{
				case "save-session":
					projectAuthenticationTestContext.SetCredentials(project.Id, session!.Id, ProjectSecret, SessionSecret!);
					return RedirectToPage(new { id = Id, sessionSource = TestSessionSource });
				case "verify-two-factor":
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
				case "logout":
					await client.LogoutAsync(session!, cancellationToken);
					if (projectAuthenticationTestContext.TryGetCredentials(project.Id, out TestSessionCredentials? testCredentials)
						&& testCredentials?.SessionId == session!.Id.ToString("D"))
					{
						projectAuthenticationTestContext.ClearCredentials(project.Id);
						ClearTestSessionTempData();
					}

					return RedirectToPage(new { id = Id, sessionSource = ManualSessionSource });
				case "provider":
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
				case "user-by-id":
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
				case "existence":
					if (string.IsNullOrWhiteSpace(UserExternalIds))
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdsRequired"], true);
						return Page();
					}

					if (SplitUserExternalIds(UserExternalIds).Length > 500)
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdsLimit"], true);
						return Page();
					}

					Guid[] externalIds = ParseUserExternalIds(UserExternalIds);
					IReadOnlySet<Guid> existingExternalIds = await client.FindExistingUserExternalIdsAsync(externalIds, cancellationToken);
					SetApiTestResult(localizer["ApiTestUserExistenceResult", existingExternalIds.Count, externalIds.Length - existingExternalIds.Count], response: new
					{
						RequestedExternalIds = externalIds,
						ExistingExternalIds = existingExternalIds.Order(),
						MissingExternalIds = externalIds.Except(existingExternalIds).Order()
					}, responseDtoName: nameof(UserExistenceDto));
					break;
				case "session-existence":
					if (string.IsNullOrWhiteSpace(SessionIds))
					{
						SetApiTestResult(localizer["ApiTestSessionIdsRequired"], true);
						return Page();
					}

					if (SplitUserExternalIds(SessionIds).Length > 500)
					{
						SetApiTestResult(localizer["ApiTestSessionIdsLimit"], true);
						return Page();
					}

					Guid[] sessionIds = ParseUserExternalIds(SessionIds);
					IReadOnlySet<Guid> existingSessionIds = await client.FindExistingSessionIdsAsync(sessionIds, cancellationToken);
					SetApiTestResult(localizer["ApiTestSessionExistenceResult", existingSessionIds.Count, sessionIds.Length - existingSessionIds.Count], response: new
					{
						RequestedSessionIds = sessionIds,
						ExistingSessionIds = existingSessionIds.Order(),
						MissingSessionIds = sessionIds.Except(existingSessionIds).Order()
					}, responseDtoName: nameof(SessionExistenceDto));
					break;
				case "user-request":
					if (string.IsNullOrWhiteSpace(Nickname))
					{
						SetApiTestResult(localizer["ApiTestUserRequestNicknameRequired"], true);
						return Page();
					}

					AuthFlowStartDto flow = await client.StartUserAuthorizationRequestAsync(Nickname, clientIpAddressService.GetCurrentIpAddress().ToString(), cancellationToken);
					SetApiTestResult(localizer["ApiTestUserRequestCreated", flow.FlowId], response: CreateAuthFlowPreview(flow), responseDtoName: nameof(AuthFlowStartDto));
					break;
				case "user-request-by-id":
					if (!Guid.TryParse(UserRequestExternalId, out Guid requestUserExternalId))
					{
						SetApiTestResult(localizer["ApiTestUserExternalIdInvalid"], true);
						return Page();
					}

					AuthFlowStartDto flowByExternalId = await client.StartUserAuthorizationRequestByExternalIdAsync(
						requestUserExternalId,
						clientIpAddressService.GetCurrentIpAddress().ToString(),
						cancellationToken);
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
		catch (UserAuthorizationRequestNicknameEmptyException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestNicknameRequired"]);
		}
		catch (UserAuthorizationRequestNicknameTooShortException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestNicknameTooShort"]);
		}
		catch (UserAuthorizationRequestNicknameTooLongException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestNicknameTooLong"]);
		}
		catch (UserAuthorizationRequestNicknameInvalidCharactersException exception)
		{
			SetApiTestExceptionResult(exception, localizer["ApiTestUserRequestNicknameInvalidCharacters"]);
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
				"existence" => localizer["ApiTestUserExternalIdsInvalid"],
				"session-existence" => localizer["ApiTestSessionIdsInvalid"],
				"provider" => localizer["ApiTestProviderIdRequired"],
				"user-by-id" or "user-request-by-id" => localizer["ApiTestUserExternalIdInvalid"],
				"verify-two-factor" => localizer["ApiTestTotpCodeRequired"],
				"user-request" => localizer["ApiTestUserRequestNicknameRequired"],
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

		if (Project is not null
			&& projectAuthenticationTestContext.TryGetCredentials(Project.Id, out TestSessionCredentials? credentials)
			&& credentials is not null)
		{
			HasTestSession = true;
			// Чинна тестова сесія є основним контекстом цієї сторінки. Її не можна
			// випадково вимкнути застарілим query-параметром sessionSource=manual.
			SessionSource = TestSessionSource;
			ProjectSecret = credentials.ProjectSecret;
			SessionId = credentials.SessionId;
			SessionSecret = credentials.SessionSecret;
		}
		else if (Project is not null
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

		if (Project is not null)
		{
			await RefreshSessionStateAsync(Project, cancellationToken);
		}

		return Project is not null;
	}

	private void ApplyTestSessionCredentials(Project project)
	{
		if (!IsUsingTestSession
			|| !projectAuthenticationTestContext.TryGetCredentials(project.Id, out TestSessionCredentials? credentials)
			|| credentials is null)
		{
			return;
		}

		ProjectSecret = credentials.ProjectSecret;
		SessionId = credentials.SessionId;
		SessionSecret = credentials.SessionSecret;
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

	private static Guid[] ParseUserExternalIds(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("Ідентифікатори користувачів не вказано.");
		}

		Guid[] externalIds = [.. SplitUserExternalIds(value)
			.Select(value => Guid.TryParse(value, out Guid externalId)
				? externalId
				: throw new ArgumentException("Ідентифікатор користувача нечинний."))
			.Distinct()];
		if (externalIds.Length is 0 or > 500)
		{
			throw new ArgumentException("Кількість ідентифікаторів користувачів нечинна.");
		}

		return externalIds;
	}

	private static string[] SplitUserExternalIds(string value)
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
					Secret = MaskSecret(ProjectSecret)
				},
				Session = request.SessionId is null
					? null
					: new
					{
						Id = request.SessionId,
						Secret = MaskSecret(SessionSecret)
					}
			},
			ClientMethod = new
			{
				Name = request.ClientMethod,
				Parameters = request.Payload is null
					? null
					: new
					{
						Type = request.PayloadType ?? request.Payload.GetType().Name,
						Data = request.Payload
					},
				Http = new
				{
					request.HttpMethod,
					request.Path,
					request.Headers
				}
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
			"provider" => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByProviderAsync),
				HttpMethod.Get,
				$"api/users/providers/{Provider}/{Uri.EscapeDataString(ProviderId ?? string.Empty)}",
				false,
				new { Provider, ProviderId },
				"ProviderIdentity"),
			"user-by-id" => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByExternalIdAsync),
				HttpMethod.Get,
				$"api/users/{UserExternalId}",
				false,
				new { ExternalId = UserExternalId },
				"Guid"),
			"existence" => CreateApiRequestPreview(
				nameof(IdentityClient.FindExistingUserExternalIdsAsync),
				HttpMethod.Post,
				"api/users/existence",
				false,
				new { ExternalIds = SplitUserExternalIds(UserExternalIds ?? string.Empty) },
				nameof(UserExistenceRequestDto)),
			"session-existence" => CreateApiRequestPreview(
				nameof(IdentityClient.FindExistingSessionIdsAsync),
				HttpMethod.Post,
				"api/sessions/existence",
				false,
				new { SessionIds = SplitUserExternalIds(SessionIds ?? string.Empty) },
				nameof(SessionExistenceRequestDto)),
			"user-request" => CreateApiRequestPreview(
				nameof(IdentityClient.StartUserAuthorizationRequestAsync),
				HttpMethod.Post,
				"api/auth-flows/user-requests",
				false,
				new StartUserAuthorizationRequestDto(Nickname, clientIpAddressService.GetCurrentIpAddress().ToString())),
			"user-request-by-id" => CreateApiRequestPreview(
				nameof(IdentityClient.StartUserAuthorizationRequestByExternalIdAsync),
				HttpMethod.Post,
				"api/auth-flows/user-requests/by-user-id",
				false,
				new StartUserAuthorizationRequestByExternalIdDto(Guid.TryParse(UserRequestExternalId, out Guid userExternalId) ? userExternalId : Guid.Empty, clientIpAddressService.GetCurrentIpAddress().ToString())),
			"verify-two-factor" => CreateApiRequestPreview(
				nameof(IdentityClient.VerifySessionTwoFactorAuthenticationAsync),
				HttpMethod.Post,
				$"api/sessions/{SessionId}/two-factor-authentication/verify",
				true,
				new VerifySessionTwoFactorAuthenticationRequestDto(TwoFactorCode)),
			"logout" => CreateApiRequestPreview(nameof(IdentityClient.LogoutAsync), HttpMethod.Delete, $"api/sessions/{SessionId}", true),
			_ => CreateApiRequestPreview("Unknown", HttpMethod.Get, string.Empty, false)
		};
	}

	private ApiTestRequestPreview CreateApiRequestPreview(
		string clientMethod,
		HttpMethod method,
		string path,
		bool requiresSession,
		object? payload = null,
		string? payloadType = null)
	{
		Dictionary<string, string> headers = new(StringComparer.Ordinal)
		{
			[ProjectAuthenticationHeaderNames.ProjectExternalId] = Project?.Data.ExternalId.Value.ToString("D") ?? string.Empty,
			[ProjectAuthenticationHeaderNames.ProjectSecret] = MaskSecret(ProjectSecret)
		};
		if (requiresSession)
		{
			headers[SessionAuthenticationHeaderNames.SessionSecret] = MaskSecret(SessionSecret);
		}

		return new(
			clientMethod,
			method.Method,
			$"/{path}",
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

	private static string MaskSecret(string? value)
	{
		return string.IsNullOrWhiteSpace(value) ? "[не передано]" : "[приховано]";
	}

	private static object CreateUserPreview(UserDto user)
	{
		return new
		{
			user.Id,
			user.ExternalId,
			user.Nickname,
			user.Permissions,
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
	string HttpMethod,
	string Path,
	IReadOnlyDictionary<string, string> Headers,
	string? SessionId,
	object? Payload,
	string? PayloadType);

/// <summary>Одне поле структурованого preview.</summary>
public sealed record ApiTestPreviewField(string Name, string Value);
