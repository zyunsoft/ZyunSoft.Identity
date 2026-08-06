using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.Workflows.UserAccountManagement;

namespace ZyunSoft.Identity.Service.Razor.Pages.Users;

/// <summary>Пошук користувачів для операторів із правом керування користувачами.</summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme, Policy = AuthorizationPolicies.ManageUsers)]
public sealed class IndexModel(UserManagementWorkflow userManagementWorkflow) : PageModel
{
	private const int PageSize = 10;

	/// <summary>Одноразове повідомлення про успішну дію.</summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>Знайдені користувачі.</summary>
	public IReadOnlyCollection<User> Users { get; private set; } = [];

	/// <summary>Пошуковий запит.</summary>
	[BindProperty(SupportsGet = true)]
	public string? Query { get; set; }

	/// <summary>Курсор поточної сторінки результатів.</summary>
	[BindProperty(SupportsGet = true)]
	public long? Cursor { get; set; }

	/// <summary>Чи завантажується попередня сторінка.</summary>
	[BindProperty(SupportsGet = true)]
	public bool Previous { get; set; }

	/// <summary>Курсор наступної сторінки.</summary>
	public long? NextCursor { get; private set; }

	/// <summary>Курсор попередньої сторінки.</summary>
	public long? PreviousCursor { get; private set; }

	/// <summary>Визначає, чи є користувач захищеним сервісним обліковим записом.</summary>
	public bool IsServiceUser(User user)
	{
		return UserManagementWorkflow.IsServiceUser(user);
	}

	/// <summary>Завантажує результати пошуку.</summary>
	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		if (!string.IsNullOrWhiteSpace(Query))
		{
			CursorPage<User> page = await userManagementWorkflow.SearchPageAsync(
				User.GetRequiredUserId(),
				Query,
				Cursor,
				Previous,
				PageSize,
				cancellationToken);
			Users = page.Items;
			NextCursor = page.NextCursor;
			PreviousCursor = page.PreviousCursor;
		}
	}
}
