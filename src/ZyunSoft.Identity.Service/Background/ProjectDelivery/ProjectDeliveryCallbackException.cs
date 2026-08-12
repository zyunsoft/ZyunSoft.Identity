using System.Net;

namespace ZyunSoft.Identity.Service.Background.ProjectDelivery;

/// <summary>Помилка доставки події на callback URL проєкту.</summary>
internal sealed class ProjectDeliveryCallbackException(
	Uri callbackUrl,
	string eventType,
	Guid deliveryId,
	int attempt,
	HttpStatusCode statusCode,
	string payload,
	string responseBody) : InvalidOperationException(
		$"Не вдалося доставити подію проєкту через callback. " +
		$"URL: {callbackUrl}; метод: POST; подія: {eventType}; " +
		$"deliveryId: {deliveryId:D}; спроба: {attempt}; " +
		$"HTTP: {(int)statusCode} ({statusCode}); payload: {payload}; " +
		$"відповідь: {responseBody}")
{
}
