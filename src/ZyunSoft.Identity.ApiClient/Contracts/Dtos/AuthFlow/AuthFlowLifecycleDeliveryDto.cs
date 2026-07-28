namespace ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;

/// <summary>Інтеграційна подія життєвого циклу auth flow.</summary>
public sealed record AuthFlowLifecycleDeliveryDto(
	Guid DeliveryId,
	Guid FlowId,
	string EventType,
	string? State,
	int Attempt);
