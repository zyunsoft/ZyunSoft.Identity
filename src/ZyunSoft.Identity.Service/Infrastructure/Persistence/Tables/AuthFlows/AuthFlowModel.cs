using System.Net;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.AuthFlows;

/// <summary>
/// Модель auth flow для кешу.
/// </summary>
internal sealed record AuthFlowModel
{
	public Guid Id { get; init; }

	public long ProjectId { get; init; }

	public IPAddress IpAddress { get; init; } = IPAddress.Loopback;

	public long Type { get; init; }

	public long Status { get; init; }

	public string Secret { get; init; } = string.Empty;

	public long? Provider { get; init; }

	public string? ProviderId { get; init; }

	public long? UserId { get; init; }

	public string? Nickname { get; init; }

	public DateTimeOffset CreatedAt { get; init; }

	public DateTimeOffset ExpiresAt { get; init; }
}
