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
	/// Секрет для підпису або перевірки запиту.
	/// </summary>
	public string? Secret { get; }

	/// <summary>
	/// Створює налаштування webhook.
	/// </summary>
	/// <param name="url">Цільовий URL.</param>
	/// <param name="secret">Секрет підпису.</param>
	/// <exception cref="ProjectAuthDeliveryWebhookUrlInvalidException">Виникає, коли URL некоректний.</exception>
	public ProjectAuthDeliveryWebhookVO(string url, string? secret = null)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
			(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
		{
			throw new ProjectAuthDeliveryWebhookUrlInvalidException();
		}

		Url = uri;
		Secret = string.IsNullOrWhiteSpace(secret) ? null : secret.Trim();
	}

	/// <summary>
	/// Повертає рядкове представлення webhook.
	/// </summary>
	public override string ToString()
	{
		return Url.ToString();
	}
}
