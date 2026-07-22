using System.Globalization;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.ApiClient;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.ApiClient.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.Name;
using ZyunSoft.Identity.Service.Localization.CurrentLanguage;
using ZyunSoft.Identity.Service.Platform.Cryptography;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Projects.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Razor.Services.ProjectApiTest;
using ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;
using ZyunSoft.Identity.Service.Workflows.ProjectManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Projects;

/// <summary>
/// Відображає та створює власні проєкти користувача.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme, Policy = AuthorizationPolicies.ManageProjects)]
public sealed class IndexModel(
	ProjectManagementWorkflow projectManagementWorkflow,
	CurrentLanguageContext currentLanguageContext,
	IStringLocalizer<ProjectsResource> localizer,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	StartAuthenticationWorkflow startAuthenticationWorkflow,
	ClientIpAddressService clientIpAddressService,
	AuthFlowBrowserContext authFlowBrowserContext,
	ProjectAuthenticationTestContext projectAuthenticationTestContext,
	ProjectApiTestClientFactory projectApiTestClientFactory) : PageModel
{
	/// <summary>
	/// Власні проєкти поточного користувача.
	/// </summary>
	public IReadOnlyCollection<OwnedProjectUsage> Projects { get; private set; } = [];

	/// <summary>
	/// Мова текстів проєктів на поточній сторінці.
	/// </summary>
	public Language Language => currentLanguageContext.Current;

	/// <summary>
	/// Назва нового проєкта.
	/// </summary>
	[BindProperty]
	public string? Name { get; set; }

	/// <summary>
	/// Опис нового проєкта.
	/// </summary>
	[BindProperty]
	public string? Description { get; set; }

	/// <summary>
	/// Створений секрет, доступний лише одразу після створення.
	/// </summary>
	[TempData]
	public string? CreatedSecret { get; set; }

	/// <summary>
	/// Зовнішній ідентифікатор щойно створеного проєкта.
	/// </summary>
	[TempData]
	public Guid? CreatedExternalId { get; set; }

	/// <summary>
	/// Одноразове повідомлення про успішну дію зі списком проєктів.
	/// </summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>Внутрішній ідентифікатор проєкта з повторно відкритою формою перевірки API.</summary>
	[TempData]
	public string? ApiTestProjectId { get; set; }

	/// <summary>Помилка запуску перевірки API.</summary>
	[TempData]
	public string? ApiTestErrorMessage { get; set; }

	/// <summary>Проєкт, для якого слід відкрити модалку перевірки API після redirect.</summary>
	[BindProperty(SupportsGet = true)]
	public long? OpenApiTestProjectId { get; set; }

	/// <summary>Секрет проєкта для створення тестового запиту авторизації.</summary>
	[BindProperty]
	public string? TestProjectSecret { get; set; }

	/// <summary>
	/// Чи потрібно відкрити форму створення проєкта.
	/// </summary>
	public bool IsCreateOpen => !ModelState.IsValid;

	/// <summary>Визначає, чи є проєкт внутрішнім сервісним проєктом Identity.</summary>
	public bool IsServiceProject(Project project)
	{
		ArgumentNullException.ThrowIfNull(project);
		return project.Data.ExternalId.Value == authenticationOptions.Value.ProjectExternalId;
	}

	/// <summary>Повертає дані модального вікна перевірки API проєкта.</summary>
	public ApiTestModalModel GetApiTestModal(Project project)
	{
		ArgumentNullException.ThrowIfNull(project);
		var projectId = project.Id.Value.ToString(CultureInfo.InvariantCulture);
		_ = projectAuthenticationTestContext.TryGetCredentials(project.Id, out TestSessionCredentials? credentials);
		_ = projectAuthenticationTestContext.TryGetProjectSecret(project.Id, out var projectSecret);
		return new(
			project,
			ApiTestProjectId == projectId || OpenApiTestProjectId == project.Id.Value,
			ApiTestProjectId == projectId ? ApiTestErrorMessage : null,
			credentials?.ProjectSecret ?? projectSecret,
			credentials?.SessionId,
			credentials?.SessionSecret);
	}

	/// <summary>
	/// Обробляє відображення власних проєктів.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання відображення.</returns>
	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		await LoadProjectsAsync(cancellationToken);
	}

	/// <summary>
	/// Створює новий проєкт.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
	{
		try
		{
			CreatedProject createdProject = await projectManagementWorkflow.CreateAsync(
				User.GetRequiredUserId(),
				Language.Ukrainian,
				new ProjectName(Name ?? string.Empty),
				new ProjectDescription(Description),
				cancellationToken);
			CreatedSecret = createdProject.Secret.Value;
			CreatedExternalId = createdProject.ExternalId.Value;

			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, ProjectErrorMessageMapper.Map(exception, localizer));
			await LoadProjectsAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>Створює реальний auth flow для перевірки інтеграції обраного проєкта.</summary>
	public async Task<IActionResult> OnPostStartAuthenticationTestAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			Project project = await projectManagementWorkflow.GetOwnAsync(
				User.GetRequiredUserId(),
				new(id),
				cancellationToken);
			if (IsServiceProject(project))
			{
				return NotFound();
			}

			if (string.IsNullOrWhiteSpace(TestProjectSecret)
				|| !project.Data.SecretHash.Matches(SecretHasher.Hash(TestProjectSecret)))
			{
				throw new ProjectSecretInvalidException();
			}

			AuthFlow flow = await startAuthenticationWorkflow.ExecuteAsync(
				project.Data.ExternalId,
				clientIpAddressService.GetCurrentIpAddress(),
				cancellationToken: cancellationToken);
			authFlowBrowserContext.Set(flow);
			projectAuthenticationTestContext.Set(flow);
			projectAuthenticationTestContext.SetProjectSecret(project.Id, TestProjectSecret);
			return RedirectToPage("/Auth/Flow/Index", new { flowId = flow.Id.Value });
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
		}
		catch (DomainException exception)
		{
			ApiTestProjectId = id.ToString(CultureInfo.InvariantCulture);
			ApiTestErrorMessage = ProjectErrorMessageMapper.Map(exception, localizer);
			return RedirectToPage();
		}
	}

	/// <summary>Виконує тестовий API-виклик через той самий типізований клієнт, що використовує цільовий проєкт.</summary>
	public async Task<IActionResult> OnPostExecuteApiTestAsync(
		long id,
		string action,
		string projectSecret,
		string? sessionId,
		string? sessionSecret,
		string? twoFactorCode,
		long? provider,
		string? providerId,
		string? userExternalIds,
		string? nickname,
		CancellationToken cancellationToken)
	{
		try
		{
			Project project = await projectManagementWorkflow.GetOwnAsync(
				User.GetRequiredUserId(),
				new ProjectId(id),
				cancellationToken);
			IdentityClient client = projectApiTestClientFactory.Create(project.Data.ExternalId.Value, projectSecret);
			SessionCredentialsDto? session = CreateSessionCredentials(sessionId, sessionSecret);

			return action switch
			{
				"two-factor" => new JsonResult(new ApiTestResult(true, null, await client.IsSessionTwoFactorAuthenticationEnabledAsync(session!, cancellationToken))),
				"verify-two-factor" => await VerifyTwoFactorAsync(client, session!, twoFactorCode, cancellationToken),
				"user" => new JsonResult(new ApiTestResult(true, null, await client.GetUserBySessionAsync(session!, cancellationToken))),
				"logout" => await LogoutAsync(client, session!, cancellationToken),
				"provider" => new JsonResult(new ApiTestResult(true, null, await client.FindUserByProviderAsync(
					provider ?? throw new ArgumentException("Provider is required."),
					providerId ?? throw new ArgumentException("Provider ID is required."),
					cancellationToken))),
				"existence" => new JsonResult(new ApiTestResult(true, null, await client.FindExistingUserExternalIdsAsync(
					ParseUserExternalIds(userExternalIds),
					cancellationToken))),
				"user-request" => new JsonResult(new ApiTestResult(true, null, await client.StartUserAuthorizationRequestAsync(
					nickname ?? throw new ArgumentException("Nickname is required."),
					clientIpAddressService.GetCurrentIpAddress().ToString(),
					cancellationToken))),
				_ => BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null))
			};
		}
		catch (TwoFactorAuthenticationCodeInvalidException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "two-factor-code-invalid"));
		}
		catch (TwoFactorAuthenticationNotEnabledException)
		{
			return StatusCode(StatusCodes.Status409Conflict,
				new ApiTestResult(false, StatusCodes.Status409Conflict, null, "two-factor-not-enabled"));
		}
		catch (SessionUnavailableException)
		{
			return NotFound(new ApiTestResult(false, StatusCodes.Status404NotFound, null, "session-unavailable"));
		}
		catch (ProjectAuthenticationFailedException)
		{
			return StatusCode(StatusCodes.Status401Unauthorized,
				new ApiTestResult(false, StatusCodes.Status401Unauthorized, null, "project-authentication-failed"));
		}
		catch (UserAuthorizationRequestTargetUnavailableException)
		{
			return NotFound(new ApiTestResult(false, StatusCodes.Status404NotFound, null, "user-request-target-unavailable"));
		}
		catch (UserAuthorizationRequestProjectUnavailableException)
		{
			return NotFound(new ApiTestResult(false, StatusCodes.Status404NotFound, null, "user-request-project-unavailable"));
		}
		catch (UserAuthorizationRequestClientIpAddressInvalidException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "user-request-client-ip-address-invalid"));
		}
		catch (UserAuthorizationRequestNicknameEmptyException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "user-request-nickname-empty"));
		}
		catch (UserAuthorizationRequestNicknameTooShortException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "user-request-nickname-too-short"));
		}
		catch (UserAuthorizationRequestNicknameTooLongException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "user-request-nickname-too-long"));
		}
		catch (UserAuthorizationRequestNicknameInvalidCharactersException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "user-request-nickname-invalid-characters"));
		}
		catch (UserAuthorizationRequestInvalidException)
		{
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, "user-request-invalid"));
		}
		catch (IdentityApiException exception)
		{
			var statusCode = (int?)exception.StatusCode ?? StatusCodes.Status502BadGateway;
			return StatusCode(statusCode, new ApiTestResult(false, statusCode, null));
		}
		catch (HttpRequestException)
		{
			return StatusCode(StatusCodes.Status502BadGateway,
				new ApiTestResult(false, StatusCodes.Status502BadGateway, null));
		}
		catch (ArgumentException)
		{
			var errorCode = action == "existence" ? "user-external-ids-invalid" : null;
			return BadRequest(new ApiTestResult(false, StatusCodes.Status400BadRequest, null, errorCode));
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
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
			throw new ArgumentException("Session credentials are invalid.");
		}

		return new SessionCredentialsDto(parsedSessionId, sessionSecret);
	}

	private static Guid[] ParseUserExternalIds(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("At least one user ID is required.");
		}

		Guid[] externalIds = [.. value
			.Split([' ', '\t', '\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Select(id => Guid.TryParse(id, out Guid parsedId)
				? parsedId
				: throw new ArgumentException("User ID is invalid."))
			.Distinct()];
		if (externalIds.Length is 0 or > 500)
		{
			throw new ArgumentException("The number of user IDs is invalid.");
		}

		return externalIds;
	}

	private static async Task<IActionResult> LogoutAsync(
		IdentityClient client,
		SessionCredentialsDto session,
		CancellationToken cancellationToken)
	{
		await client.LogoutAsync(session, cancellationToken);
		return new JsonResult(new ApiTestResult(true, null, true));
	}

	private static async Task<IActionResult> VerifyTwoFactorAsync(
		IdentityClient client,
		SessionCredentialsDto session,
		string? code,
		CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);
		await client.VerifySessionTwoFactorAuthenticationAsync(session, code, cancellationToken);
		return new JsonResult(new ApiTestResult(true, null, true));
	}

	private async Task LoadProjectsAsync(CancellationToken cancellationToken)
	{
		Projects = await projectManagementWorkflow.GetOwnWithUsageAsync(User.GetRequiredUserId(), cancellationToken);
	}
}
