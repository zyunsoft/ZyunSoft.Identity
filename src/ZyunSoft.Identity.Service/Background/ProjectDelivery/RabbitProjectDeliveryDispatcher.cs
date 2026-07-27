using System.Globalization;
using System.Text.Json;

using RabbitMQ.Client;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

using ProjectAggregate = ZyunSoft.Identity.Service.Features.Project.Project;

namespace ZyunSoft.Identity.Service.Background.ProjectDelivery;

/// <summary>Доставляє інтеграційні події проєкту через RabbitMQ.</summary>
internal sealed class RabbitProjectDeliveryDispatcher(
	IHttpClientFactory httpClientFactory,
	IConnection rabbitMqConnection,
	JsonSerializerOptions jsonSerializerOptions) : ProjectDeliveryDispatcher
{
	private const string CallbackHttpClientName = "ProjectDeliveryCallback";

	/// <inheritdoc />
	public override async Task DispatchAsync(
		ProjectAggregate project,
		string eventType,
		Guid deliveryId,
		int attempt,
		object message,
		CancellationToken cancellationToken = default)
	{
		switch (project.Data.AuthCompletion.Type)
		{
			case ProjectAuthCompletionType.MessageBroker:
				await DispatchMessageAsync(project, eventType, deliveryId, attempt, message, cancellationToken);
				return;
			case ProjectAuthCompletionType.Redirect when string.Equals(
				eventType,
				ProjectDeliveryEventTypes.SessionTerminated,
				StringComparison.Ordinal):
				await DispatchCallbackAsync(project, eventType, deliveryId, attempt, message, cancellationToken);
				return;
			case ProjectAuthCompletionType.Disabled:
				break;
			case ProjectAuthCompletionType.Redirect:
				break;
			default:
				throw new InvalidOperationException("Через RabbitMQ можна доставляти лише події проєктів з відповідним способом завершення авторизації.");
		}
	}

	private async Task DispatchMessageAsync(
		ProjectAggregate project,
		string eventType,
		Guid deliveryId,
		int attempt,
		object message,
		CancellationToken cancellationToken)
	{
		ProjectAuthCompletionBroker broker = project.Data.AuthCompletion.Broker
			?? throw new InvalidOperationException("Message broker auth delivery is not configured.");
		ReadOnlyMemory<byte> body = JsonSerializer.SerializeToUtf8Bytes(message, jsonSerializerOptions);
		await using IChannel channel = await rabbitMqConnection.CreateChannelAsync(
			new CreateChannelOptions(
				publisherConfirmationsEnabled: true,
				publisherConfirmationTrackingEnabled: true),
			cancellationToken);
		BasicProperties properties = new()
		{
			ContentType = "application/json",
			DeliveryMode = DeliveryModes.Persistent,
			MessageId = deliveryId.ToString("D"),
			Type = eventType,
			Headers = new Dictionary<string, object?>
			{
				[ProjectDeliveryHeaderNames.EventType] = eventType,
				[ProjectDeliveryHeaderNames.DeliveryId] = deliveryId.ToString("D"),
				[ProjectDeliveryHeaderNames.Attempt] = attempt
			}
		};
		await channel.BasicPublishAsync(
			broker.ExchangeName,
			broker.RoutingKey ?? string.Empty,
			mandatory: true,
			basicProperties: properties,
			body: body,
			cancellationToken: cancellationToken);
	}

	private async Task DispatchCallbackAsync(
		ProjectAggregate project,
		string eventType,
		Guid deliveryId,
		int attempt,
		object message,
		CancellationToken cancellationToken)
	{
		Uri? callbackUrl = project.Data.AuthCompletion.Redirect?.SessionTerminationCallbackUrl;
		if (callbackUrl is null)
		{
			return;
		}

		HttpClient client = httpClientFactory.CreateClient(CallbackHttpClientName);
		using HttpRequestMessage request = new(HttpMethod.Post, callbackUrl)
		{
			Content = JsonContent.Create(message, options: jsonSerializerOptions)
		};
		_ = request.Headers.TryAddWithoutValidation(ProjectDeliveryHeaderNames.EventType, eventType);
		_ = request.Headers.TryAddWithoutValidation(ProjectDeliveryHeaderNames.DeliveryId, deliveryId.ToString("D"));
		_ = request.Headers.TryAddWithoutValidation(ProjectDeliveryHeaderNames.Attempt, attempt.ToString(CultureInfo.InvariantCulture));

		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
	}
}
