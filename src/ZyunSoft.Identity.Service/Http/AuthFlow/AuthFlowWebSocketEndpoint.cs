using System.Net.WebSockets;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Http.AuthFlow;

/// <summary>
/// Надає браузеру WebSocket-канал для конкретного auth flow.
/// </summary>
internal static class AuthFlowWebSocketEndpoint
{
	/// <summary>Повертає актуальний стан flow для резервної перевірки після розриву WebSocket.</summary>
	internal static async Task<IResult> GetStatusAsync(
		Guid flowId,
		string? expectedStep,
		AuthFlowRepository authFlowRepository,
		AuthFlowBrowserContext authFlowBrowserContext,
		CancellationToken cancellationToken)
	{
		AuthFlowAggregate? flow = await authFlowRepository.FindByIdAsync(new AuthFlowId(flowId), cancellationToken);
		if (flow is null)
		{
			return Results.Ok(new { updated = true });
		}

		if (!authFlowBrowserContext.HasAccess(flow))
		{
			return Results.NotFound();
		}

		return Results.Ok(new { updated = !HasExpectedStep(flow, expectedStep) });
	}

	/// <summary>
	/// Приймає WebSocket браузера після перевірки доступу до auth flow.
	/// </summary>
	/// <param name="context">Поточний HTTP-контекст.</param>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="expectedStep">Назва кроку flow, зміни якого очікує браузер.</param>
	/// <param name="authFlowRepository">Сховище auth flow.</param>
	/// <param name="authFlowBrowserContext">Контекст доступу браузера до auth flow.</param>
	/// <param name="notifier">Нотифікатор змін auth flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання обробки WebSocket-з'єднання.</returns>
	internal static async Task HandleAsync(
		HttpContext context,
		Guid flowId,
		string? expectedStep,
		AuthFlowRepository authFlowRepository,
		AuthFlowBrowserContext authFlowBrowserContext,
		AuthFlowWebSocketNotifier notifier,
		CancellationToken cancellationToken)
	{
		if (!context.WebSockets.IsWebSocketRequest)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			return;
		}

		AuthFlowAggregate flow;
		try
		{
			flow = await authFlowRepository.GetByIdAsync(new AuthFlowId(flowId), cancellationToken);
		}
		catch (AuthFlowNotFoundException)
		{
			context.Response.StatusCode = StatusCodes.Status404NotFound;
			return;
		}

		if (!authFlowBrowserContext.HasAccess(flow))
		{
			context.Response.StatusCode = StatusCodes.Status404NotFound;
			return;
		}

		using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
		await notifier.SubscribeAsync(
			flowId,
			socket,
			async () =>
			{
				try
				{
					AuthFlowAggregate currentFlow = await authFlowRepository.GetByIdAsync(new AuthFlowId(flowId), cancellationToken);
					return !HasExpectedStep(currentFlow, expectedStep);
				}
				catch (AuthFlowNotFoundException)
				{
					return true;
				}
			},
			cancellationToken);
	}

	private static bool HasExpectedStep(AuthFlowAggregate flow, string? expectedStep)
	{
		return string.Equals(
			flow.Step.GetType().Name,
			expectedStep ?? nameof(AuthenticationStep),
			StringComparison.Ordinal);
	}
}
