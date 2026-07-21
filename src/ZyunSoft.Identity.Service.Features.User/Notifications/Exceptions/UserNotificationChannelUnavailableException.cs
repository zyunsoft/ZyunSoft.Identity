using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Notifications.Exceptions;

/// <summary>Виникає, коли користувач вмикає канал без відповідного підключеного акаунта.</summary>
public sealed class UserNotificationChannelUnavailableException : DomainException;
