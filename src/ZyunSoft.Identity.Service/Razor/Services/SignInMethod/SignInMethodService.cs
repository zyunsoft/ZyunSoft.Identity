using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Discord;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Google;
using ZyunSoft.Identity.Service.Features.AuthFlow.Provider.Telegram;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.RequiredProviders;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Razor.Models;
using ZyunSoft.Identity.Service.SharedKernel.Enums;

namespace ZyunSoft.Identity.Service.Razor.Services.SignInMethod;

/// <summary>
/// Формує список способів входу для Razor-сторінок.
/// </summary>
public sealed class SignInMethodService(
	IDiscordAuthService discordAuthService,
	ITelegramAuthService telegramAuthService,
	IGoogleAuthService googleAuthService)
{
	/// <summary>
	/// Будує список способів входу.
	/// </summary>
	public IReadOnlyList<SignInMethodViewModel> Build(Project project, AuthFlow? authFlow, User? user)
	{
		ArgumentNullException.ThrowIfNull(project);

		ProjectRequiredProviders requiredProviders = project.Data.RequiredProviders;
		var discordConnected = user?.Data.HasProvider(Provider.Discord) ?? false;
		var telegramConnected = user?.Data.HasProvider(Provider.Telegram) ?? false;
		var googleConnected = user?.Data.HasProvider(Provider.Google) ?? false;

		return
		[
			new SignInMethodViewModel
			{
				Name = "Discord",
				Icon = "fa-brands:discord",
				Description = "Вхід через Discord",
				IsRequired = requiredProviders.Contains(Provider.Discord),
				IsConnected = discordConnected,
				Url = authFlow is not null
					? discordAuthService.BuildAuthorizeUrl(authFlow)
					: null
			},
			new SignInMethodViewModel
			{
				Name = "Telegram",
				Icon = "mdi:telegram",
				Description = "Вхід через Telegram",
				IsRequired = requiredProviders.Contains(Provider.Telegram),
				IsConnected = telegramConnected,
				Url = authFlow is not null
					? telegramAuthService.BuildAuthorizeUrl(authFlow)
					: null
			},
			new SignInMethodViewModel
			{
				Name = "Google",
				Icon = "logos:google-icon",
				Description = "Додатковий спосіб входу",
				IsRequired = requiredProviders.Contains(Provider.Google),
				IsConnected = googleConnected,
				Url = authFlow is not null
					? googleAuthService.BuildAuthorizeUrl(authFlow)
					: null
			}
		];
	}
}
