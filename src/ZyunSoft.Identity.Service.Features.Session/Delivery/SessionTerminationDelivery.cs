using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Session.Delivery;

/// <summary>Запис outbox доставки події завершення сесії.</summary>
public sealed record SessionTerminationDelivery(
	Guid Id,
	SessionId SessionId,
	ProjectId ProjectId,
	int AttemptCount,
	DateTimeOffset NextAttemptAt,
	DateTimeOffset ExpiresAt,
	string? LastError);
