using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.DeletionDelivery;

/// <summary>Outbox-запис доставки події видалення користувача.</summary>
public sealed record UserDeletionDelivery(
	Guid Id,
	Guid ExternalUserId,
	ProjectId ProjectId,
	int AttemptCount,
	DateTimeOffset NextAttemptAt,
	DateTimeOffset ExpiresAt,
	string? LastError);
