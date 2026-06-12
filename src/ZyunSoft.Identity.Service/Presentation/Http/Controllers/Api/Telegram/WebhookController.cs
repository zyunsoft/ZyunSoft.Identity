using Microsoft.AspNetCore.Mvc;

namespace ZyunSoft.Identity.Service.Presentation.Http.Controllers.Api.Telegram;

/// <summary>
/// Контролер прийому Telegram webhook.
/// </summary>
[ApiController]
[Route("api/telegram/webhook")]
public sealed class WebhookController : ControllerBase
{
	/// <summary>
	/// Приймає POST-запити від Telegram webhook.
	/// </summary>
	[HttpPost]
	public IActionResult Post(CancellationToken cancellationToken = default)
	{
		cancellationToken.ThrowIfCancellationRequested();
		return NoContent();
	}
}
