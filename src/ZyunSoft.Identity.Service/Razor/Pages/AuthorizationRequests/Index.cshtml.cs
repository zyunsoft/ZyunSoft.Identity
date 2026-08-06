using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;
using ZyunSoft.Identity.Service.Localization.CurrentLanguage;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Constants;
using ZyunSoft.Identity.Service.Razor.Middlewares.Authentication;
using ZyunSoft.Identity.Service.Razor.Pages.AuthorizationRequests.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

namespace ZyunSoft.Identity.Service.Razor.Pages.AuthorizationRequests;

/// <summary>Відображає адресні запити авторизації поточного користувача.</summary>
[Authorize(AuthenticationSchemes = AuthenticationDefaults.Scheme)]
public sealed class IndexModel(
	GetUserAuthorizationRequestsWorkflow getUserAuthorizationRequestsWorkflow,
	ApproveUserAuthorizationRequestWorkflow approveUserAuthorizationRequestWorkflow,
	RejectUserAuthorizationRequestWorkflow rejectUserAuthorizationRequestWorkflow,
	ConfirmIdentityAuthenticationWorkflow confirmIdentityAuthenticationWorkflow,
	UserTotpAuthentication userTotpAuthentication,
	ProjectRepository projectRepository,
	AuthFlowBrowserContext authFlowBrowserContext,
	CurrentLanguageContext currentLanguageContext,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	IStringLocalizer<AuthorizationRequestsResource> localizer) : PageModel
{
	private const int PageSize = 10;

	/// <summary>Курсор сторінки запитів.</summary>
	[BindProperty(SupportsGet = true)]
	public Guid? Cursor { get; set; }

	/// <summary>Чи потрібно завантажити попередню сторінку.</summary>
	[BindProperty(SupportsGet = true)]
	public bool Previous { get; set; }
	/// <summary>Чинні адресні запити.</summary>
	public IReadOnlyCollection<UserAuthorizationRequest> Requests { get; private set; } = [];

	/// <summary>Курсор наступної сторінки запитів.</summary>
	public Guid? NextCursor { get; private set; }

	/// <summary>Курсор попередньої сторінки запитів.</summary>
	public Guid? PreviousCursor { get; private set; }

	/// <summary>Чи потрібно показувати поле TOTP у модалці підтвердження.</summary>
	public bool RequiresTotpCode { get; private set; }

	/// <summary>Мова відображення проєктів.</summary>
	public Language Language => currentLanguageContext.Current;

	/// <summary>Одноразове повідомлення про результат операції.</summary>
	[TempData]
	public string? SuccessMessage { get; set; }

	/// <summary>Одноразове повідомлення про помилку.</summary>
	[TempData]
	public string? ErrorMessage { get; set; }

	/// <summary>Ідентифікатор модалки, яку слід відкрити повторно після помилки.</summary>
	public Guid? PendingApprovalId { get; private set; }

	/// <summary>Завантажує список доступних користувачу запитів.</summary>
	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		await LoadAsync(cancellationToken);
	}

	/// <summary>Підтверджує адресний запит.</summary>
	public async Task<IActionResult> OnPostApproveAsync(Guid flowId, string? totpCode, CancellationToken cancellationToken)
	{
		ResetFlashMessages();
		try
		{
			UserAuthorizationRequestApprovalResult result = await approveUserAuthorizationRequestWorkflow.ExecuteAsync(
				new AuthFlowId(flowId),
				User.GetRequiredUserId(),
				User.GetRequiredSessionId(),
				totpCode,
				cancellationToken);
			if (result.RequiresProviderConnection)
			{
				authFlowBrowserContext.Set(result.Flow);
				return RedirectToPage("/Auth/Flow/Index", new { flowId = result.Flow.Id.Value });
			}

			Project identityProject = await projectRepository.GetByExternalIdAsync(
				new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
				cancellationToken);
			_ = await confirmIdentityAuthenticationWorkflow.ExecuteAsync(
				result.Flow,
				identityProject.Id,
				hasExistingIdentitySession: true,
				enqueueRedirectCallback: true,
				cancellationToken: cancellationToken);
			SuccessMessage = localizer["Approved"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ErrorMessage = MapError(exception);
			await LoadAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>Відхиляє адресний запит.</summary>
	public async Task<IActionResult> OnPostRejectAsync(Guid flowId, CancellationToken cancellationToken)
	{
		ResetFlashMessages();
		try
		{
			await rejectUserAuthorizationRequestWorkflow.ExecuteAsync(
				new AuthFlowId(flowId),
				User.GetRequiredUserId(),
				cancellationToken);
			SuccessMessage = localizer["Rejected"].Value;
			return RedirectToPage();
		}
		catch (DomainException exception)
		{
			ErrorMessage = MapError(exception);
			await LoadAsync(cancellationToken);
			return Page();
		}
	}

	/// <summary>Повертає локалізовану назву провайдера.</summary>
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

	/// <summary>Чи очікує адресний запит підключення обов'язкового способу входу.</summary>
	public bool RequiresProviderConnection(AuthFlow flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		return flow.Step is AddProviderStep;
	}

	private async Task LoadAsync(CancellationToken cancellationToken)
	{
		UserId userId = User.GetRequiredUserId();
		CursorPage<UserAuthorizationRequest, Guid> page = await getUserAuthorizationRequestsWorkflow.ExecutePageAsync(
			userId,
			Cursor,
			Previous,
			PageSize,
			cancellationToken);
		Requests = page.Items;
		NextCursor = page.NextCursor;
		PreviousCursor = page.PreviousCursor;
		RequiresTotpCode = await userTotpAuthentication.IsEnabledAsync(userId, cancellationToken);
	}

	private string MapError(DomainException exception)
	{
		return exception switch
		{
			AuthFlowNotFoundException or AuthFlowExpiredException => localizer["NoRequests"].Value,
			AuthFlowInvalidTransitionException => localizer["RequestNoLongerAvailable"].Value,
			TotpCodeInvalidException => localizer["TotpCodeInvalid"].Value,
			_ => throw exception
		};
	}

	private void ResetFlashMessages()
	{
		SuccessMessage = null;
		ErrorMessage = null;
		_ = TempData.Remove(nameof(SuccessMessage));
		_ = TempData.Remove(nameof(ErrorMessage));
	}
}
