using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Broker;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Enums;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Webhook;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.Name;
using ZyunSoft.Identity.Service.Features.Project.RequiredProviders;
using ZyunSoft.Identity.Service.Features.Project.Translation;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Platform.Cryptography;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Projects.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.Razor.Services.ProjectAuthenticationTest;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;
using ZyunSoft.Identity.Service.Workflows.ProjectManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Projects;

/// <summary>
/// Редагує власний проєкт користувача.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme, Policy = AuthorizationPolicies.ManageProjects)]
public sealed class EditModel(
	ProjectManagementWorkflow projectManagementWorkflow,
	UserTotpAuthentication userTotpAuthentication,
	IStringLocalizer<ProjectsResource> localizer,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	StartAuthenticationWorkflow startAuthenticationWorkflow,
	ClientIpAddressService clientIpAddressService,
	AuthFlowBrowserContext authFlowBrowserContext,
	ProjectAuthenticationTestContext projectAuthenticationTestContext) : PageModel
{
	/// <summary>
	/// Проєкт для редагування.
	/// </summary>
	public Project? Project { get; private set; }

	/// <summary>
	/// Чи є проєкт внутрішнім сервісним проєктом Identity.
	/// </summary>
	public bool IsServiceProject { get; private set; }

	/// <summary>
	/// Українська назва проєкта.
	/// </summary>
	[BindProperty]
	public string? UkrainianName { get; set; }

	/// <summary>
	/// Український опис проєкта.
	/// </summary>
	[BindProperty]
	public string? UkrainianDescription { get; set; }

	/// <summary>
	/// Англійська назва проєкта.
	/// </summary>
	[BindProperty]
	public string? EnglishName { get; set; }

	/// <summary>
	/// Англійський опис проєкта.
	/// </summary>
	[BindProperty]
	public string? EnglishDescription { get; set; }

	/// <summary>Чи є Discord обов'язковим.</summary>
	[BindProperty]
	public bool DiscordRequired { get; set; }

	/// <summary>Чи є Telegram обов'язковим.</summary>
	[BindProperty]
	public bool TelegramRequired { get; set; }

	/// <summary>Чи є Google обов'язковим.</summary>
	[BindProperty]
	public bool GoogleRequired { get; set; }

	/// <summary>Тип доставки успішної авторизації.</summary>
	[BindProperty]
	public ProjectAuthDeliveryType AuthDeliveryType { get; set; }

	/// <summary>URL webhook.</summary>
	[BindProperty]
	public string? WebhookUrl { get; set; }

	/// <summary>Назва RabbitMQ exchange.</summary>
	[BindProperty]
	public string? BrokerExchangeName { get; set; }

	/// <summary>RabbitMQ ключ маршрутизації.</summary>
	[BindProperty]
	public string? BrokerRoutingKey { get; set; }

	/// <summary>Секрет проєкта для перевірки реальної інтеграції.</summary>
	[BindProperty]
	public string? TestProjectSecret { get; set; }

	/// <summary>Код TOTP для збереження змін проєкта.</summary>
	[BindProperty]
	public string? SaveTotpCode { get; set; }

	/// <summary>Код TOTP для оновлення секрету проєкта.</summary>
	[BindProperty]
	public string? RotateSecretTotpCode { get; set; }

	/// <summary>Код TOTP для видалення проєкта.</summary>
	[BindProperty]
	public string? DeleteTotpCode { get; set; }

	/// <summary>Чи увімкнено TOTP у поточного користувача.</summary>
	public bool HasTotp { get; private set; }

	/// <summary>
	/// Новий секрет після ротації.
	/// </summary>
	public string? NewSecret => TempData[nameof(NewSecret)] as string;

	/// <summary>
	/// Одноразове повідомлення про успішне збереження.
	/// </summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>
	/// Перше повідомлення помилки поточної форми.
	/// </summary>
	public string? ErrorMessage => ModelState.TryGetValue(string.Empty, out ModelStateEntry? entry)
		? entry.Errors
		.Select(error => error.ErrorMessage)
		.FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
		: null;

	/// <summary>Чи потрібно після відповіді сервера повторно відкрити форму перевірки авторизації.</summary>
	public bool IsAuthenticationTestOpen => ModelState.TryGetValue(nameof(TestProjectSecret), out ModelStateEntry? entry)
		&& entry.Errors.Count > 0;

	/// <summary>Чи потрібно після відповіді сервера повторно відкрити форму оновлення секрету.</summary>
	public bool IsSecretRotationOpen => ModelState.TryGetValue(nameof(RotateSecretTotpCode), out ModelStateEntry? entry)
		&& entry.Errors.Count > 0;

	/// <summary>
	/// Відображає налаштування проєкта.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання відображення.</returns>
	public async Task<IActionResult> OnGetAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			Project = await GetOwnProjectAsync(id, cancellationToken);
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
		}

		SetProjectProperties(Project);
		return Page();
	}

	/// <summary>
	/// Зберігає зміни проєкта.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostSaveAsync(long id, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(EnglishName) && !string.IsNullOrWhiteSpace(EnglishDescription))
		{
			_ = await GetOwnProjectAsync(id, cancellationToken);
			ModelState.AddModelError(nameof(EnglishName), localizer["EnglishNameRequired"]);
			return Page();
		}

		try
		{
			Project currentProject = await GetOwnProjectAsync(id, cancellationToken);
			IReadOnlyCollection<ProjectTranslationUpdate> translations =
			[
				new(
					Language.Ukrainian,
					new ProjectName(UkrainianName ?? string.Empty),
					new ProjectDescription(UkrainianDescription))
			];
			IReadOnlyCollection<Language> languagesToRemove = [];
			if (!string.IsNullOrWhiteSpace(EnglishName))
			{
				translations =
				[
					.. translations,
					new(
						Language.English,
						new ProjectName(EnglishName),
						new ProjectDescription(EnglishDescription))
				];
			}
			else
			{
				languagesToRemove = [Language.English];
			}

			await projectManagementWorkflow.UpdateAsync(
				User.GetRequiredUserId(),
				new ProjectId(id),
				translations,
				languagesToRemove,
				IsServiceProject ? currentProject.Data.RequiredProviders : CreateRequiredProviders(),
				IsServiceProject ? currentProject.Data.AuthDelivery : CreateAuthDelivery(),
				SaveTotpCode,
				cancellationToken);
			SuccessMessage = localizer["ProjectSaved"].Value;
			return RedirectToPage(new { id });
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
		}
		catch (TotpCodeInvalidException exception)
		{
			ModelState.AddModelError(nameof(SaveTotpCode), ProjectErrorMessageMapper.Map(exception, localizer));
			Project = await GetOwnProjectAsync(id, cancellationToken);
			return Page();
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(string.Empty, ProjectErrorMessageMapper.Map(exception, localizer));
			Project = await projectManagementWorkflow.GetOwnAsync(
				User.GetRequiredUserId(),
				new ProjectId(id),
				cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Ротує секрет проєкта.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostRotateSecretAsync(long id, CancellationToken cancellationToken)
	{
		ProjectSecret secret;
		try
		{
			_ = await GetOwnProjectAsync(id, cancellationToken);
			if (IsServiceProject)
			{
				ModelState.AddModelError(string.Empty, localizer["ServiceProjectSecretRotationNotAllowed"]);
				return Page();
			}

			secret = await projectManagementWorkflow.RotateSecretAsync(
				User.GetRequiredUserId(),
				new ProjectId(id),
				RotateSecretTotpCode,
				cancellationToken);
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
		}
		catch (TotpCodeInvalidException exception)
		{
			ModelState.AddModelError(nameof(RotateSecretTotpCode), ProjectErrorMessageMapper.Map(exception, localizer));
			Project = await GetOwnProjectAsync(id, cancellationToken);
			return Page();
		}

		TempData[nameof(NewSecret)] = secret.Value;
		return RedirectToPage(new { id });
	}

	/// <summary>Створює реальний auth flow для перевірки інтеграції проєкта.</summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Перенаправлення на створений auth flow.</returns>
	public async Task<IActionResult> OnPostStartAuthenticationTestAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			Project project = await GetOwnProjectAsync(id, cancellationToken);
			if (IsServiceProject)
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
			return RedirectToPage("/Auth/Flow/Index", new { flowId = flow.Id.Value });
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
		}
		catch (DomainException exception)
		{
			ModelState.AddModelError(nameof(TestProjectSecret), ProjectErrorMessageMapper.Map(exception, localizer));
			Project = await GetOwnProjectAsync(id, cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Видаляє проєкт.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Перенаправлення до списку.</returns>
	public async Task<IActionResult> OnPostDeleteAsync(long id, CancellationToken cancellationToken)
	{
		try
		{
			_ = await GetOwnProjectAsync(id, cancellationToken);
			if (IsServiceProject)
			{
				ModelState.AddModelError(string.Empty, localizer["ServiceProjectDeletionNotAllowed"]);
				return Page();
			}

			await projectManagementWorkflow.DeleteAsync(
				User.GetRequiredUserId(),
				new ProjectId(id),
				DeleteTotpCode,
				cancellationToken);
			TempData[nameof(SuccessMessage)] = localizer["ProjectDeleted"].Value;
		}
		catch (ProjectNotFoundException)
		{
			return NotFound();
		}
		catch (TotpCodeInvalidException exception)
		{
			ModelState.AddModelError(nameof(DeleteTotpCode), ProjectErrorMessageMapper.Map(exception, localizer));
			Project = await GetOwnProjectAsync(id, cancellationToken);
			return Page();
		}

		return RedirectToPage("Index");
	}

	private void SetProjectProperties(Project project)
	{
		ArgumentNullException.ThrowIfNull(project);

		Dictionary<Language, ProjectTranslation> translations = project.Data.Translations.ToDictionary(translation => translation.Language);
		if (translations.TryGetValue(Language.Ukrainian, out ProjectTranslation? ukrainian))
		{
			UkrainianName = ukrainian.Name.Value;
			UkrainianDescription = ukrainian.Description.Value;
		}

		if (translations.TryGetValue(Language.English, out ProjectTranslation? english))
		{
			EnglishName = english.Name.Value;
			EnglishDescription = english.Description.Value;
		}

		DiscordRequired = project.Data.RequiredProviders.Contains(Provider.Discord);
		TelegramRequired = project.Data.RequiredProviders.Contains(Provider.Telegram);
		GoogleRequired = project.Data.RequiredProviders.Contains(Provider.Google);
		AuthDeliveryType = project.Data.AuthDelivery.Type;
		WebhookUrl = project.Data.AuthDelivery.Webhook?.Url.ToString();
		BrokerExchangeName = project.Data.AuthDelivery.Broker?.ExchangeName;
		BrokerRoutingKey = project.Data.AuthDelivery.Broker?.RoutingKey;
	}

	private async Task<Project> GetOwnProjectAsync(long id, CancellationToken cancellationToken)
	{
		Project project = await projectManagementWorkflow.GetOwnAsync(
			User.GetRequiredUserId(),
			new ProjectId(id),
			cancellationToken);
		Project = project;
		IsServiceProject = project.Data.ExternalId.Value == authenticationOptions.Value.ProjectExternalId;
		HasTotp = await userTotpAuthentication.IsEnabledAsync(User.GetRequiredUserId(), cancellationToken);
		return project;
	}

	private ProjectRequiredProviders CreateRequiredProviders()
	{
		Provider providers = Provider.None;
		if (DiscordRequired)
		{
			providers |= Provider.Discord;
		}

		if (TelegramRequired)
		{
			providers |= Provider.Telegram;
		}

		if (GoogleRequired)
		{
			providers |= Provider.Google;
		}

		return new ProjectRequiredProviders(providers);
	}

	private ProjectAuthDelivery CreateAuthDelivery()
	{
		return AuthDeliveryType switch
		{
			ProjectAuthDeliveryType.Disabled => ProjectAuthDelivery.CreateDisabled(),
			ProjectAuthDeliveryType.Webhook => ProjectAuthDelivery.CreateWebhook(new ProjectAuthDeliveryWebhook(WebhookUrl ?? string.Empty)),
			ProjectAuthDeliveryType.MessageBroker => ProjectAuthDelivery.CreateBroker(
				new ProjectAuthDeliveryBroker(BrokerExchangeName ?? string.Empty, BrokerRoutingKey)),
			_ => throw new InvalidOperationException()
		};
	}
}
