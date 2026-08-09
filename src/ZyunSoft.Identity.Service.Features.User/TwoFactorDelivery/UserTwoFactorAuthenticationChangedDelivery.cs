using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorDelivery;

/// <summary>Outbox-запис доставки зміни стану двоетапної перевірки.</summary>
public sealed record UserTwoFactorAuthenticationChangedDelivery(
	Guid Id,
	Guid ExternalUserId,
	bool Enabled,
	ProjectId ProjectId,
	int AttemptCount,
	DateTimeOffset NextAttemptAt,
	DateTimeOffset ExpiresAt,
	string? LastError);
