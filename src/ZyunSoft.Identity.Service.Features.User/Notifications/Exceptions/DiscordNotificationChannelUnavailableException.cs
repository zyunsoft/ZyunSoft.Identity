using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Exceptions;

/// <summary>Виникає, коли Discord-бот не може відкрити приватний канал із користувачем.</summary>
public sealed class DiscordNotificationChannelUnavailableException : DomainException;
