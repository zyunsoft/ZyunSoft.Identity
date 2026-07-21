using System.Net.WebSockets;

using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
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
		AuthFlowRepository authFlowRepository,
		ProjectRepository projectRepository,
		IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
		AuthFlowBrowserContext authFlowBrowserContext,
		CancellationToken cancellationToken)
	{
		AuthFlowAggregate? flow = await authFlowRepository.FindByIdAsync(new AuthFlowId(flowId), cancellationToken);
		if (flow is null)
		{
			return Results.Ok(new { updated = true });
		}

		Project identityProject = await projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
			cancellationToken);
		if (flow.ProjectId != identityProject.Id || !authFlowBrowserContext.HasAccess(flow))
		{
			return Results.NotFound();
		}

		return Results.Ok(new { updated = flow.Step is not AuthenticationStep });
	}

	/// <summary>
	/// Приймає WebSocket браузера після перевірки доступу до auth flow.
	/// </summary>
	/// <param name="context">Поточний HTTP-контекст.</param>
	/// <param name="flowId">Ідентифікатор auth flow.</param>
	/// <param name="authFlowRepository">Сховище auth flow.</param>
	/// <param name="projectRepository">Сховище проєктів.</param>
	/// <param name="authenticationOptions">Налаштування системного проєкта.</param>
	/// <param name="authFlowBrowserContext">Контекст доступу браузера до auth flow.</param>
	/// <param name="notifier">Нотифікатор змін auth flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання обробки WebSocket-з'єднання.</returns>
	internal static async Task HandleAsync(
		HttpContext context,
		Guid flowId,
		AuthFlowRepository authFlowRepository,
		ProjectRepository projectRepository,
		IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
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

		Project identityProject = await projectRepository.GetByExternalIdAsync(
			new ProjectExternalId(authenticationOptions.Value.ProjectExternalId),
			cancellationToken);
		if (flow.ProjectId != identityProject.Id || !authFlowBrowserContext.HasAccess(flow))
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
					return currentFlow.Step is not AuthenticationStep;
				}
				catch (AuthFlowNotFoundException)
				{
					return true;
				}
			},
			cancellationToken);
	}
}
