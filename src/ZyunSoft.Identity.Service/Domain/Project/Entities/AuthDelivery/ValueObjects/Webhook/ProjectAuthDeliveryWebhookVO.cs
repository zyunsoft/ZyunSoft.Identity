using ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Webhook.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Project.Entities.AuthDelivery.ValueObjects.Webhook;

/// <summary>
/// Налаштування доставки через webhook.
/// </summary>
public sealed record ProjectAuthDeliveryWebhookVO
{
	/// <summary>
	/// Цільовий URL webhook.
	/// </summary>
	public Uri Url { get; }

	/// <summary>
	/// Створює налаштування webhook.
	/// </summary>
	/// <param name="url">Цільовий URL.</param>
	/// <exception cref="ProjectAuthDeliveryWebhookUrlInvalidException">Виникає, коли URL некоректний.</exception>
	public ProjectAuthDeliveryWebhookVO(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
			(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
		{
			throw new ProjectAuthDeliveryWebhookUrlInvalidException();
		}

		Url = uri;
	}

	/// <summary>
	/// Повертає рядкове представлення webhook.
	/// </summary>
	public override string ToString()
	{
		return Url.ToString();
	}
}
