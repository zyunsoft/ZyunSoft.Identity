using System.Globalization;
using System.Text.Json;

using RabbitMQ.Client;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

using ProjectAggregate = ZyunSoft.Identity.Service.Features.Project.Project;

namespace ZyunSoft.Identity.Service.Background.ProjectDelivery;

/// <summary>Доставляє інтеграційні події проєкту через налаштований канал.</summary>
internal sealed class ConfiguredProjectDeliveryDispatcher(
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
			case ProjectAuthCompletionType.Redirect:
				await DispatchCallbackAsync(project, eventType, deliveryId, attempt, message, cancellationToken);
				return;
			case ProjectAuthCompletionType.Disabled:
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
		Uri? callbackUrl = project.Data.AuthCompletion.Redirect?.EventCallbackUrl;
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
		if (response.IsSuccessStatusCode)
		{
			return;
		}

		var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
		var payload = JsonSerializer.Serialize(message, jsonSerializerOptions);
		throw new ProjectDeliveryCallbackException(
			callbackUrl,
			eventType,
			deliveryId,
			attempt,
			response.StatusCode,
			Truncate(payload),
			Truncate(responseBody));
	}

	private static string Truncate(string value)
	{
		const int maxLength = 1800;
		return value.Length <= maxLength ? value : $"{value[..maxLength]}…";
	}
}
