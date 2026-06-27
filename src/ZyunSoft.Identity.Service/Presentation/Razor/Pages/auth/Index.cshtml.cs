#pragma warning disable CS1591

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Application.Context;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Infrastructure.Configuration.Authentication;
using ZyunSoft.Identity.Service.Presentation.Razor.Enums;
using ZyunSoft.Identity.Service.Presentation.Razor.Mapping;
using ZyunSoft.Identity.Service.Presentation.Razor.Services;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.auth;

[AllowAnonymous]
public sealed class IndexModel(
	ProjectRepository projectRepository,
	AuthFlowRepository authFlowRepository,
	IClientIpAddressService clientIpAddressService,
	ICurrentLanguageContext currentLanguageContext,
	IOptions<AuthenticationEnvironmentOptions> authenticationEnvironmentOptions) : PageModel
{
	public AuthFlowState FlowType { get; private set; } = AuthFlowState.Authentication;
	public Guid? Uuid { get; private set; }
	public string? Nickname { get; private set; }
	public string? ConfirmationCode { get; private set; }
	public string? ErrorCode { get; private set; }
	public bool IsTwoFactorEnabled { get; private set; }
	public IReadOnlyList<SignInMethodViewModel> SignInMethods { get; private set; } = [];
	public Project? CurrentProject { get; private set; }
	public Language CurrentLanguage { get; private set; }

	public async Task<IActionResult> OnGetAsync(
		Guid? uuid = null,
		string? nickname = null,
		string? code = null,
		bool? twofa = null,
		string? error = null,
		CancellationToken cancellationToken = default)
	{
		Project fallbackProject = await projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationEnvironmentOptions.Value.ProjectExternalId),
			cancellationToken);

		CurrentProject = fallbackProject;
		CurrentLanguage = currentLanguageContext.Current;
		Nickname = string.IsNullOrWhiteSpace(nickname) ? null : nickname.Trim();
		ConfirmationCode = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
		ErrorCode = string.IsNullOrWhiteSpace(error) ? null : error.Trim().ToLowerInvariant();
		IsTwoFactorEnabled = twofa ?? false;
		SignInMethods = BuildSignInMethods();
		ViewData["Nickname"] = Nickname;

		if (uuid.HasValue)
		{
			AuthFlow? authFlow = await authFlowRepository.FindByIdAsync(
				new AuthFlowId(uuid.Value),
				cancellationToken);

			if (authFlow is null)
			{
				FlowType = AuthFlowState.Missing;
				Uuid = null;
				return Page();
			}

			CurrentProject = await projectRepository.GetByIdAsync(
				authFlow.Data.ProjectId,
				cancellationToken);
			CurrentLanguage = currentLanguageContext.Current;

			return ApplyAuthFlow(authFlow);
		}

		IpAddress ipAddress = clientIpAddressService.GetCurrentIpAddress();
		ProjectId projectId = fallbackProject.Id;

		AuthFlow? existingAuthFlow = await authFlowRepository.FindByIpAndProjectIdAsync(
			ipAddress,
			projectId,
			cancellationToken);

		if (existingAuthFlow is null)
		{
			existingAuthFlow = AuthFlow.CreateAuthentication(projectId, ipAddress);
			_ = await authFlowRepository.SaveAsync(existingAuthFlow.Data, existingAuthFlow.Id, cancellationToken);
		}

		return ApplyAuthFlow(existingAuthFlow);
	}

	public Task<IActionResult> OnPostConfirmAsync(Guid uuid, CancellationToken cancellationToken = default)
	{
		_ = uuid;
		_ = cancellationToken;

		return Task.FromResult<IActionResult>(Redirect("/auth"));
	}

	public Task<IActionResult> OnPostCancelAsync(Guid uuid, CancellationToken cancellationToken = default)
	{
		_ = uuid;
		_ = cancellationToken;

		return Task.FromResult<IActionResult>(Redirect("/auth"));
	}

	public Task<IActionResult> OnPostStartRegistrationAsync(
		string nickname,
		CancellationToken cancellationToken = default)
	{
		_ = nickname;
		_ = cancellationToken;

		return Task.FromResult<IActionResult>(Redirect("/auth"));
	}

	public Task<IActionResult> OnPostStartAuthenticationAsync(CancellationToken cancellationToken = default)
	{
		_ = cancellationToken;

		return Task.FromResult<IActionResult>(Redirect("/auth"));
	}

	private PageResult ApplyAuthFlow(AuthFlow authFlow)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		Uuid = authFlow.Id.Value;
		FlowType = AuthFlowStateMapper.Map(authFlow);
		Nickname = authFlow.Data.Nickname?.Value ?? Nickname;

		return Page();
	}

	private static IReadOnlyList<SignInMethodViewModel> BuildSignInMethods()
	{
		return
		[
			new SignInMethodViewModel
			{
				Name = "Discord",
				Icon = "fa-brands:discord",
				Description = "Вхід через Discord.",
				IsRequired = true,
				IsConnected = true
			},
			new SignInMethodViewModel
			{
				Name = "Telegram",
				Icon = "mdi:telegram",
				Description = "Вхід через Telegram.",
				IsRequired = true,
				IsConnected = false
			},
			new SignInMethodViewModel
			{
				Name = "Google",
				Icon = "logos:google-icon",
				Description = "Додатковий спосіб входу.",
				IsRequired = false,
				IsConnected = true
			}
		];
	}
}

public sealed class SignInMethodViewModel
{
	public required string Name { get; init; }

	public required string Icon { get; init; }

	public required string Description { get; init; }

	public bool IsRequired { get; init; }

	public bool IsConnected { get; init; }
}

#pragma warning restore CS1591
