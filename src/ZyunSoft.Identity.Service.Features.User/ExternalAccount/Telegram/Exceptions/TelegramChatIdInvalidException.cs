using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.ExternalAccount.Telegram.Exceptions;

/// <summary>Виникає, коли ідентифікатор Telegram-акаунта не є чинним chat ID.</summary>
public sealed class TelegramChatIdInvalidException : DomainException;
