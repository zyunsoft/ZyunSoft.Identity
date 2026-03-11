using Microsoft.AspNetCore.Mvc;

namespace ZyunSoft.Identity.Service.Presentation.Http.Controllers.Api.Telegram;

/// <summary>
/// Контролер прийому Telegram webhook.
/// </summary>
[ApiController]
[Route("api/providers/telegram/webhook")]
public sealed class WebhookController : ControllerBase
{
	/// <summary>
	/// Повертає 404 для GET-запитів до webhook endpoint.
	/// </summary>
	[HttpGet]
	public IActionResult Get()
	{
		return new JsonResult(new { StatusCode = 1 });
	}

	/// <summary>
	/// Приймає POST-запити від Telegram webhook.
	/// </summary>
	[HttpPost]
	public IActionResult Post()
	{
		return NoContent();
	}
}
