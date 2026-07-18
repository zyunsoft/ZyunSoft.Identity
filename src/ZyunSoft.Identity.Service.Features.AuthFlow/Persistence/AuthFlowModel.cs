using System.Net;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Persistence;

/// <summary>
/// Redis-модель auth flow.
/// </summary>
internal sealed record AuthFlowModel
{
	public Guid Id { get; init; }

	public long ProjectId { get; init; }

	public IPAddress IpAddress { get; init; } = IPAddress.Loopback;

	public string Secret { get; init; } = string.Empty;

	public DateTimeOffset CreatedAt { get; init; }

	public DateTimeOffset ExpiresAt { get; init; }

	public string StepType { get; init; } = string.Empty;

	public string StepData { get; init; } = string.Empty;
}
