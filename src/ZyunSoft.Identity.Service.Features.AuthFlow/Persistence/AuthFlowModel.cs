using System.Net;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Модель auth flow для persistence і кешу.
/// </summary>
internal sealed record AuthFlowModel
{
	public Guid Id { get; init; }

	public long ProjectId { get; init; }

	public long? TargetUserId { get; init; }

	public IPAddress IpAddress { get; init; } = IPAddress.Loopback;

	public string State { get; init; } = string.Empty;

	public string Secret { get; init; } = string.Empty;

	public DateTimeOffset CreatedAt { get; init; }

	public DateTimeOffset ExpiresAt { get; init; }

	public string StepType { get; init; } = string.Empty;

	public string StepData { get; init; } = string.Empty;
}
