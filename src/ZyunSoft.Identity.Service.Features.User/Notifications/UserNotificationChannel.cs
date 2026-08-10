namespace ZyunSoft.Identity.Service.Features.User.Notifications;

/// <summary>Канал доставки користувацького сповіщення.</summary>
public enum UserNotificationChannel : long
{
	/// <summary>Telegram-бот.</summary>
	Telegram = 1,

	/// <summary>Discord-бот.</summary>
	Discord = 2
}
