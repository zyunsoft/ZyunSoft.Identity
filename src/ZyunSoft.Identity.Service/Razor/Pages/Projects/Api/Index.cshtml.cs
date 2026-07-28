using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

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
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Projects.Resources;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.ProjectManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Projects.Api;

/// <summary>Надає окремий екран для перевірки інтеграції API проєкта.</summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme, Policy = AuthorizationPolicies.ManageProjects)]
public sealed class IndexModel(
	ProjectManagementWorkflow projectManagementWorkflow,
	ClientIpAddressService clientIpAddressService,
	ProjectApiTestClientFactory projectApiTestClientFactory,
	CurrentLanguageContext currentLanguageContext,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	IStringLocalizer<ProjectsResource> localizer) : PageModel
{
	/// <summary>Дія створення тестового запиту авторизації.</summary>
	public const string StartAuthenticationAction = "start-authentication";

	/// <summary>Дія створення сесії з підтвердженого auth flow.</summary>
	public const string CreateSessionAction = "create-session";

	/// <summary>Дія перевірки та завантаження даних сесії.</summary>
	public const string LoadSessionAction = "load-session";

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
	[BindProperty(SupportsGet = true)]
	public string? AuthFlowId { get; set; }

	/// <summary>Результат останньої виконаної API-перевірки.</summary>
	public string? ApiTestMessage { get; private set; }

	/// <summary>Позначає, що результат API-перевірки є помилкою.</summary>
	public bool IsApiTestError { get; private set; }

	/// <summary>Структурований preview запиту та відповіді для перегляду в інтерфейсі.</summary>
	public ApiTestPreview? ApiTestPreview { get; private set; }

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

	/// <summary>Визначає, чи потрібно очистити збережені credentials сесії після logout.</summary>
	public bool ShouldClearSessionCredentials { get; private set; }

	/// <summary>Відображає сторінку перевірки API.</summary>
	public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
	{
		return await LoadProjectAsync(cancellationToken) ? Page() : NotFound();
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

			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				SetApiTestResult(localizer["ApiTestProjectSecretRequired"], true);
				return Page();
			}

			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, ProjectSecret);
			SessionCredentialsDto? session = CreateSessionCredentials(SessionId, SessionSecret);
			if (action is LoadSessionAction or VerifyTwoFactorAction or LogoutAction && session is null)
			{
				SetApiTestResult(localizer["ApiTestSessionCredentialsRequired"], true);
				return Page();
			}

			switch (action)
			{
				case StartAuthenticationAction:
					{
						AuthFlowStartDto flow = await client.StartAuthFlowAsync(
							clientIpAddressService.GetCurrentIpAddress().ToString(),
							AuthFlow.CreateIntegrationTestState(),
							cancellationToken);
						return Redirect(client.CreateAuthFlowUri(flow).AbsoluteUri);
					}
				case CreateSessionAction:
					{
						if (!Guid.TryParse(AuthFlowId, out Guid flowId))
						{
							SetApiTestResult(localizer["ApiTestAuthFlowIdInvalid"], true);
							return Page();
						}

						SessionCredentialsDto createdSession = await client.CreateSessionFromConfirmedAuthFlowAsync(flowId, cancellationToken);
						SessionId = createdSession.Id.ToString("D");
						SessionSecret = createdSession.Secret;
						await RefreshSessionStateAsync(project, cancellationToken);
						SetApiTestResult(
							localizer["ApiTestUserRequestSessionReceived"],
							response: createdSession,
							responseDtoName: nameof(SessionCredentialsDto));
						break;
					}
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
				case LoadSessionAction:
					if (SessionInspectionError is not null || SessionUser is null || IsSessionTwoFactorAuthenticationEnabled is null)
					{
						SetApiTestResult(SessionInspectionError ?? localizer["ApiTestSessionUnavailable"], true);
						return Page();
					}

					SetApiTestResult(
						localizer["ApiTestSessionLoaded", SessionUser.Nickname],
						response: new
						{
							User = CreateUserPreview(SessionUser),
							TwoFactorAuthenticationEnabled = IsSessionTwoFactorAuthenticationEnabled.Value
						},
						responseDtoName: "SessionInspectionResponse");
					break;
				case LogoutAction:
					await client.LogoutAsync(session!, cancellationToken);
					Guid loggedOutSessionId = session!.Id;
					SessionId = null;
					SessionSecret = null;
					ShouldClearSessionCredentials = true;
					SetApiTestResult(
						localizer["ApiTestLogoutSucceeded"],
						response: new { SessionId = loggedOutSessionId, Completed = true },
						responseDtoName: "LogoutResponse");
					break;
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
				CheckUserExistenceAction => localizer["ApiTestUserExternalIdsInvalid"],
				CheckSessionExistenceAction => localizer["ApiTestSessionIdsInvalid"],
				FindUserByProviderAction => localizer["ApiTestProviderIdRequired"],
				FindUserByNicknameAction => localizer["ApiTestNicknameRequired"],
				FindUserByExternalIdAction or CreateUserRequestByExternalIdAction => localizer["ApiTestUserExternalIdInvalid"],
				VerifyTwoFactorAction => localizer["ApiTestTotpCodeRequired"],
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

		if (Project is not null)
		{
			if (Project.Data.ExternalId.Value == authenticationOptions.Value.ProjectExternalId)
			{
				Project = null;
				return false;
			}

			await RefreshSessionStateAsync(Project, cancellationToken);
		}

		return Project is not null;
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
					Secret = ProjectSecret
				},
				Session = request.SessionId is null
					? null
					: new
					{
						Id = request.SessionId,
						Secret = SessionSecret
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
			FindUserByProviderAction => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByProviderAsync),
				$"/api/users/providers/{Provider}/{Uri.EscapeDataString(ProviderId ?? string.Empty)}",
				false,
				new { Provider, ProviderId },
				"ProviderIdentity"),
			FindUserByNicknameAction => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByNicknameAsync),
				$"/api/users/by-nickname/{Uri.EscapeDataString(Nickname ?? string.Empty)}",
				false,
				new { Nickname },
				"string"),
			FindUserByExternalIdAction => CreateApiRequestPreview(
				nameof(IdentityClient.FindUserByExternalIdAsync),
				$"/api/users/{UserExternalId}",
				false,
				new { ExternalId = UserExternalId },
				"Guid"),
			CheckUserExistenceAction => CreateApiRequestPreview(
				nameof(IdentityClient.FindExistingUserExternalIdsAsync),
				"/api/users/existence",
				false,
				new { ExternalIds = SplitUuids(UserExternalIds ?? string.Empty) },
				nameof(UserExistenceRequestDto)),
			CheckSessionExistenceAction => CreateApiRequestPreview(
				nameof(IdentityClient.FindExistingSessionIdsAsync),
				"/api/sessions/existence",
				false,
				new { SessionIds = SplitUuids(SessionIds ?? string.Empty) },
				nameof(SessionExistenceRequestDto)),
			CreateUserRequestByExternalIdAction => CreateApiRequestPreview(
				nameof(IdentityClient.StartUserAuthorizationRequestByExternalIdAsync),
				"/api/auth-flows/user-requests/by-user-id",
				false,
				new StartUserAuthorizationRequestByExternalIdDto(Guid.TryParse(UserRequestExternalId, out Guid userExternalId) ? userExternalId : Guid.Empty, clientIpAddressService.GetCurrentIpAddress().ToString(), Guid.NewGuid().ToString("N"))),
			CreateSessionAction => CreateApiRequestPreview(
				nameof(IdentityClient.CreateSessionFromConfirmedAuthFlowAsync),
				$"/api/auth-flows/{AuthFlowId}/session",
				false,
				new { FlowId = AuthFlowId },
				"Guid"),
			LoadSessionAction => CreateApiRequestPreview(
				nameof(IdentityClient.GetUserBySessionAsync),
				$"/api/sessions/{SessionId}/user",
				true),
			VerifyTwoFactorAction => CreateApiRequestPreview(
				nameof(IdentityClient.VerifySessionTwoFactorAuthenticationAsync),
				$"/api/sessions/{SessionId}/two-factor-authentication/verify",
				true,
				new VerifySessionTwoFactorAuthenticationRequestDto(TwoFactorCode)),
			LogoutAction => CreateApiRequestPreview(nameof(IdentityClient.LogoutAsync), $"/api/sessions/{SessionId}", true),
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
		Dictionary<string, string?> headers = new(StringComparer.Ordinal)
		{
			[ProjectAuthenticationHeaderNames.ProjectExternalId] = Project?.Data.ExternalId.Value.ToString("D") ?? string.Empty,
			[ProjectAuthenticationHeaderNames.ProjectSecret] = ProjectSecret
		};
		if (requiresSession)
		{
			headers[SessionAuthenticationHeaderNames.SessionSecret] = SessionSecret;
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
			flow.Secret,
			flow.AuthorizationUrl,
			flow.State,
			flow.QrCode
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
	IReadOnlyDictionary<string, string?> Headers,
	string? SessionId,
	object? Payload,
	string? PayloadType);

/// <summary>Одне поле структурованого preview.</summary>
public sealed record ApiTestPreviewField(string Name, string Value);
