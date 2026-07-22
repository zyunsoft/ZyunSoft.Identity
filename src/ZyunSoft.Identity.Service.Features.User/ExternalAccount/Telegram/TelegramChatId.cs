using System.Globalization;

using ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram;

/// <summary>Типізований ідентифікатор чату користувача в Telegram.</summary>
public sealed record TelegramChatId(long Value)
{
	/// <summary>Створює ідентифікатор із загального рядкового ID зовнішнього акаунта.</summary>
	public static TelegramChatId FromProviderId(string providerId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
		return long.TryParse(providerId, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
			? new TelegramChatId(value)
			: throw new TelegramChatIdInvalidException();
	}
}
