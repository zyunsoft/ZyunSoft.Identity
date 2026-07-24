using System.Globalization;
using System.Net;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;

using ZyunSoft.Identity.ApiClient;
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

	/// <summary>Визначає, чи має проєкт збережену тестову сесію.</summary>
	public bool HasTestSession { get; private set; }

	/// <summary>Визначає, чи обрано збережену тестову сесію.</summary>
	public bool IsUsingTestSession => string.Equals(SessionSource, TestSessionSource, StringComparison.Ordinal);

	/// <summary>Користувач, якому належить вказана сесія.</summary>
	public UserDto? SessionUser { get; private set; }

	/// <summary>Визначає, чи увімкнено двоетапну перевірку для сесії.</summary>
	public bool? IsSessionTwoFactorAuthenticationEnabled { get; private set; }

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
					SetApiTestResult(localizer["ApiTestTotpVerified"]);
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
					SetApiTestResult(providerUser is null ? localizer["ApiTestUserNotFound"] : localizer["ApiTestUserFound", providerUser.Nickname], providerUser is null);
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
						userByExternalId is null);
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
					SetApiTestResult(localizer["ApiTestUserExistenceResult", existingExternalIds.Count, externalIds.Length - existingExternalIds.Count]);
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
					SetApiTestResult(localizer["ApiTestSessionExistenceResult", existingSessionIds.Count, sessionIds.Length - existingSessionIds.Count]);
					break;
				case "user-request":
					if (string.IsNullOrWhiteSpace(Nickname))
					{
						SetApiTestResult(localizer["ApiTestUserRequestNicknameRequired"], true);
						return Page();
					}

					AuthFlowStartDto flow = await client.StartUserAuthorizationRequestAsync(Nickname, clientIpAddressService.GetCurrentIpAddress().ToString(), cancellationToken);
					SetApiTestResult(localizer["ApiTestUserRequestCreated", flow.FlowId]);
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
					SetApiTestResult(localizer["ApiTestUserRequestCreated", flowByExternalId.FlowId]);
					break;
				default:
					return BadRequest();
			}

			return Page();
		}
		catch (TwoFactorAuthenticationCodeInvalidException)
		{
			SetApiTestResult(localizer["ApiTestTotpCodeInvalid"], true);
		}
		catch (TwoFactorAuthenticationNotEnabledException)
		{
			SetApiTestResult(localizer["ApiTestTotpNotEnabled"], true);
		}
		catch (SessionUnavailableException)
		{
			SetApiTestResult(localizer["ApiTestSessionUnavailable"], true);
		}
		catch (SessionExistenceRequestInvalidException)
		{
			SetApiTestResult(localizer["ApiTestSessionIdsInvalid"], true);
		}
		catch (ProjectAuthenticationFailedException)
		{
			SetApiTestResult(localizer["ApiTestProjectAuthenticationFailed"], true);
		}
		catch (UserAuthorizationRequestClientIpAddressInvalidException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestClientIpAddressInvalid"], true);
		}
		catch (UserAuthorizationRequestNicknameEmptyException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestNicknameRequired"], true);
		}
		catch (UserAuthorizationRequestNicknameTooShortException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestNicknameTooShort"], true);
		}
		catch (UserAuthorizationRequestNicknameTooLongException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestNicknameTooLong"], true);
		}
		catch (UserAuthorizationRequestNicknameInvalidCharactersException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestNicknameInvalidCharacters"], true);
		}
		catch (UserAuthorizationRequestTargetUnavailableException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestTargetUnavailable"], true);
		}
		catch (UserAuthorizationRequestProjectUnavailableException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestProjectUnavailable"], true);
		}
		catch (UserAuthorizationRequestInvalidException)
		{
			SetApiTestResult(localizer["ApiTestUserRequestInvalid"], true);
		}
		catch (UserProviderInvalidException)
		{
			SetApiTestResult(localizer["ApiTestProviderInvalid"], true);
		}
		catch (IdentityApiException exception)
		{
			SetApiTestResult(localizer["ApiTestRequestFailed", (int?)exception.StatusCode ?? StatusCodes.Status502BadGateway], true);
		}
		catch (HttpRequestException)
		{
			SetApiTestResult(localizer["ApiTestRequestFailed", StatusCodes.Status502BadGateway], true);
		}
		catch (ArgumentException)
		{
			SetApiTestResult(action switch
			{
				"existence" => localizer["ApiTestUserExternalIdsInvalid"],
				"session-existence" => localizer["ApiTestSessionIdsInvalid"],
				"provider" => localizer["ApiTestProviderIdRequired"],
				"user-by-id" or "user-request-by-id" => localizer["ApiTestUserExternalIdInvalid"],
				"verify-two-factor" => localizer["ApiTestTotpCodeRequired"],
				"user-request" => localizer["ApiTestUserRequestNicknameRequired"],
				_ => localizer["ApiTestSessionCredentialsRequired"]
			}, true);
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
			if (IsUsingTestSession && string.IsNullOrWhiteSpace(SessionId))
			{
				SessionId = credentials.SessionId;
			}

			if (IsUsingTestSession && string.IsNullOrWhiteSpace(SessionSecret))
			{
				SessionSecret = credentials.SessionSecret;
			}

			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				ProjectSecret = credentials.ProjectSecret;
			}
		}
		else if (Project is not null
			&& (TempData["project-authentication-test-project-id"] as string) == Project.Id.Value.ToString(CultureInfo.InvariantCulture)
			&& TempData["project-authentication-test-session-id"] is string sessionId
			&& TempData["project-authentication-test-session-secret"] is string sessionSecret
			&& TempData["project-authentication-test-project-secret"] is string projectSecret)
		{
			if (string.IsNullOrWhiteSpace(SessionId))
			{
				SessionId = sessionId;
			}

			if (string.IsNullOrWhiteSpace(SessionSecret))
			{
				SessionSecret = sessionSecret;
			}

			if (string.IsNullOrWhiteSpace(ProjectSecret))
			{
				ProjectSecret = projectSecret;
			}

			HasTestSession = true;
			if (IsUsingTestSession)
			{
				SessionId = sessionId;
				SessionSecret = sessionSecret;
			}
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

	private void SetApiTestResult(string message, bool isError = false)
	{
		ApiTestMessage = message;
		IsApiTestError = isError;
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
}
