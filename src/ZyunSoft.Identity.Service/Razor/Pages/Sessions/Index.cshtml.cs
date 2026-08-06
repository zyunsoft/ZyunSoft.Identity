using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Localization.CurrentLanguage;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.Sessions.Resources;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.SessionManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Sessions;

/// <summary>
/// Відображає активні сесії поточного користувача.
/// </summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(
	SessionManagementWorkflow sessionManagementWorkflow,
	CurrentLanguageContext currentLanguageContext,
	IStringLocalizer<SessionsResource> localizer,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions) : PageModel
{
	private const int PageSize = 10;

	/// <summary>
	/// Обраний проєкт, сесії якого потрібно відобразити.
	/// </summary>
	[BindProperty(SupportsGet = true)]
	public long? ProjectId { get; set; }

	/// <summary>Курсор сторінки сесій.</summary>
	[BindProperty(SupportsGet = true)]
	public Guid? Cursor { get; set; }

	/// <summary>Чи потрібно завантажити попередню сторінку.</summary>
	[BindProperty(SupportsGet = true)]
	public bool Previous { get; set; }

	/// <summary>
	/// Групи активних сесій після застосування фільтра.
	/// </summary>
	public IReadOnlyCollection<UserSessionProjectGroup> SessionGroups { get; private set; } = [];

	/// <summary>
	/// Усі проєкти, які мають активні сесії користувача.
	/// </summary>
	public IReadOnlyCollection<UserSessionProjectGroup> FilterProjects { get; private set; } = [];

	/// <summary>Курсор наступної сторінки сесій.</summary>
	public Guid? NextCursor { get; private set; }

	/// <summary>Курсор попередньої сторінки сесій.</summary>
	public Guid? PreviousCursor { get; private set; }

	/// <summary>
	/// Ідентифікатор сесії, з якої користувач відкрив сторінку.
	/// </summary>
	public SessionId CurrentSessionId => User.GetRequiredSessionId();

	/// <summary>
	/// Мова назв та описів проєктів.
	/// </summary>
	public Language Language => currentLanguageContext.Current;

	/// <summary>
	/// Одноразове повідомлення про успішну дію.
	/// </summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>
	/// Одноразове повідомлення про помилку.
	/// </summary>
	[TempData]
	public string? ErrorMessage { get; set; }

	/// <summary>
	/// Ідентифікатор сесії, модалку завершення якої потрібно повторно відкрити після помилки.
	/// </summary>
	public Guid? SessionPendingDeletionId { get; private set; }

	/// <summary>
	/// Обробляє відображення сесій.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання відображення.</returns>
	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		await LoadSessionsAsync(cancellationToken);
	}

	/// <summary>
	/// Видаляє обрану не поточну сесію.
	/// </summary>
	/// <param name="sessionId">UUID ідентифікатор сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostDeleteAsync(Guid sessionId, CancellationToken cancellationToken)
	{
		try
		{
			await sessionManagementWorkflow.DeleteAsync(
				User.GetRequiredUserId(),
				new SessionId(sessionId),
				CurrentSessionId,
				cancellationToken);
			SuccessMessage = localizer["SessionDeleted"].Value;
			return RedirectToPage(new { ProjectId, Cursor, Previous });
		}
		catch (DomainException exception)
		{
			SessionPendingDeletionId = sessionId;
			ErrorMessage = SessionErrorMessageMapper.Map(exception, localizer);
			await LoadSessionsAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>
	/// Завершує всі інші активні сесії користувача.
	/// </summary>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostDeleteOthersAsync(CancellationToken cancellationToken)
	{
		var deletedCount = await sessionManagementWorkflow.DeleteOthersAsync(
			User.GetRequiredUserId(),
			CurrentSessionId,
			cancellationToken: cancellationToken);
		SuccessMessage = deletedCount > 0
			? localizer["OtherSessionsDeleted"].Value
			: localizer["NoOtherSessions"].Value;
		return RedirectToPage(new { ProjectId, Cursor, Previous });
	}

	/// <summary>
	/// Завершує всі інші активні сесії користувача у вказаному проєкті.
	/// </summary>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат запиту.</returns>
	public async Task<IActionResult> OnPostDeleteProjectOthersAsync(long projectId, CancellationToken cancellationToken)
	{
		var deletedCount = await sessionManagementWorkflow.DeleteOthersAsync(
			User.GetRequiredUserId(),
			CurrentSessionId,
			new ProjectId(projectId),
			cancellationToken);
		SuccessMessage = deletedCount > 0
			? localizer["ProjectOtherSessionsDeleted"].Value
			: localizer["NoOtherSessions"].Value;
		return RedirectToPage(new { ProjectId, Cursor, Previous });
	}

	/// <summary>Чи існує принаймні одна інша активна сесія.</summary>
	public bool HasOtherSessions => FilterProjects
		.SelectMany(group => group.Sessions)
		.Any(session => session.Id != CurrentSessionId);

	/// <summary>Чи існує принаймні одна інша активна сесія у вказаній групі.</summary>
	/// <param name="group">Група сесій проєкта.</param>
	/// <returns><see langword="true"/>, якщо так.</returns>
	public bool HasOtherSessionsInGroup(UserSessionProjectGroup group)
	{
		ArgumentNullException.ThrowIfNull(group);

		return group.Sessions.Any(session => session.Id != CurrentSessionId);
	}

	/// <summary>
	/// Повертає локалізовану назву провайдера сесії.
	/// </summary>
	/// <param name="provider">Провайдер сесії.</param>
	/// <returns>Назва провайдера.</returns>
	public string GetProviderName(Provider provider)
	{
		return provider switch
		{
			Provider.Discord => localizer["ProviderDiscord"].Value,
			Provider.Telegram => localizer["ProviderTelegram"].Value,
			Provider.Google => localizer["ProviderGoogle"].Value,
			Provider.None => throw new NotImplementedException(),
			_ => provider.ToString()
		};
	}

	private async Task LoadSessionsAsync(CancellationToken cancellationToken)
	{
		UserId userId = User.GetRequiredUserId();
		FilterProjects = await sessionManagementWorkflow.GetAsync(userId, cancellationToken: cancellationToken);
		if (FilterProjects.Count == 0)
		{
			SessionGroups = [];
			return;
		}

		var selectedProjectId = ProjectId;
		if (selectedProjectId is null || !FilterProjects.Any(group => group.Project.Id.Value == selectedProjectId))
		{
			selectedProjectId = FilterProjects
				.FirstOrDefault(group => group.Project.Data.ExternalId.Value == authenticationOptions.Value.ProjectExternalId)
				?.Project.Id.Value
				?? FilterProjects.First().Project.Id.Value;
			ProjectId = selectedProjectId;
		}

		UserSessionProjectGroup selectedGroup = FilterProjects.First(group => group.Project.Id.Value == selectedProjectId);
		CursorPage<Session, Guid> page = await sessionManagementWorkflow.GetPageAsync(
			userId,
			selectedGroup.Project.Id,
			Cursor,
			Previous,
			PageSize,
			cancellationToken);
		NextCursor = page.NextCursor;
		PreviousCursor = page.PreviousCursor;
		SessionGroups = [new UserSessionProjectGroup(selectedGroup.Project, page.Items)];
	}
}
