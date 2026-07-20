using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;

using RabbitMQ.Client;

using ZyunSoft.Identity.ApiClient.Contracts.AuthFlow;
using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Broker;
using ZyunSoft.Identity.Service.Features.Project.AuthDelivery.Enums;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

using ProjectAggregate = ZyunSoft.Identity.Service.Features.Project.Project;

namespace ZyunSoft.Identity.Service.Background.AuthFlowDelivery;

/// <summary>Доставляє підтверджений auth flow через HTTP webhook або RabbitMQ.</summary>
internal sealed class HttpRabbitProjectAuthenticationDeliveryDispatcher(
	IHttpClientFactory httpClientFactory,
	IConnection rabbitMqConnection,
	JsonSerializerOptions jsonSerializerOptions) : ProjectAuthenticationDeliveryDispatcher
{
	/// <inheritdoc />
	public override async Task DispatchAsync(
		ProjectAggregate project,
		AuthFlowDeliveryDto message,
		CancellationToken cancellationToken = default)
	{
		switch (project.Data.AuthDelivery.Type)
		{
			case ProjectAuthDeliveryType.Webhook:
				await DispatchWebhookAsync(project, message, cancellationToken);
				return;
			case ProjectAuthDeliveryType.MessageBroker:
				await DispatchMessageAsync(project, message, cancellationToken);
				return;
			case ProjectAuthDeliveryType.Disabled:
				break;
			default:
				throw new InvalidOperationException("Auth delivery is disabled for the project.");
		}
	}

	private async Task DispatchWebhookAsync(
		ProjectAggregate project,
		AuthFlowDeliveryDto message,
		CancellationToken cancellationToken)
	{
		Uri webhookUrl = project.Data.AuthDelivery.Webhook?.Url
			?? throw new InvalidOperationException("Webhook auth delivery is not configured.");
		var body = JsonSerializer.SerializeToUtf8Bytes(message, jsonSerializerOptions);
		var signature = CreateWebhookSignature(project, body);
		using HttpRequestMessage request = new(HttpMethod.Post, webhookUrl)
		{
			Content = new ByteArrayContent(body)
		};
		request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		request.Headers.Add(AuthFlowDeliveryHeaderNames.DeliveryId, message.DeliveryId.ToString("D"));
		request.Headers.Add(AuthFlowDeliveryHeaderNames.Attempt, message.Attempt.ToString(CultureInfo.InvariantCulture));
		request.Headers.Add(AuthFlowDeliveryHeaderNames.Signature, $"sha256={signature}");
		using HttpResponseMessage response = await httpClientFactory.CreateClient().SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
	}

	private async Task DispatchMessageAsync(
		ProjectAggregate project,
		AuthFlowDeliveryDto message,
		CancellationToken cancellationToken)
	{
		ProjectAuthDeliveryBroker broker = project.Data.AuthDelivery.Broker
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
			MessageId = message.DeliveryId.ToString("D")
		};
		await channel.BasicPublishAsync(
			broker.ExchangeName,
			broker.RoutingKey ?? string.Empty,
			mandatory: true,
			basicProperties: properties,
			body: body,
			cancellationToken: cancellationToken);
	}

	private static string CreateWebhookSignature(ProjectAggregate project, ReadOnlySpan<byte> body)
	{
		return AuthFlowDeliveryWebhookSignature.CreateFromSecretHash(project.Data.SecretHash.Value, body);
	}
}
