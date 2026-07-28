using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.User.NicknameDelivery;

/// <summary>Outbox-запис доставки події зміни нікнейма.</summary>
public sealed record UserNicknameChangedDelivery(
	Guid Id,
	Guid ExternalUserId,
	string PreviousNickname,
	string Nickname,
	ProjectId ProjectId,
	int AttemptCount,
	DateTimeOffset NextAttemptAt,
	DateTimeOffset ExpiresAt,
	string? LastError);
