using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Name;
using ZyunSoft.Identity.Service.Localization.CurrentLanguage;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Projects.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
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
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions) : PageModel
{
	private const int PageSize = 10;

	/// <summary>
	/// Власні проєкти поточного користувача.
	/// </summary>
	public IReadOnlyCollection<OwnedProjectUsage> Projects { get; private set; } = [];

	/// <summary>Курсор поточної сторінки.</summary>
	[BindProperty(SupportsGet = true)]
	public long? Cursor { get; set; }

	/// <summary>Чи завантажується попередня сторінка.</summary>
	[BindProperty(SupportsGet = true)]
	public bool Previous { get; set; }

	/// <summary>Курсор наступної сторінки.</summary>
	public long? NextCursor { get; private set; }

	/// <summary>Курсор попередньої сторінки.</summary>
	public long? PreviousCursor { get; private set; }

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

	private async Task LoadProjectsAsync(CancellationToken cancellationToken)
	{
		CursorPage<OwnedProjectUsage> page = await projectManagementWorkflow.GetOwnWithUsagePageAsync(
			User.GetRequiredUserId(),
			Cursor,
			Previous,
			PageSize,
			cancellationToken);
		Projects = page.Items;
		NextCursor = page.NextCursor;
		PreviousCursor = page.PreviousCursor;
	}
}
