using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.Service.Domain.Session;

namespace ZyunSoft.Identity.Service.Application.Mapping;

/// <summary>
/// Мапер сесій.
/// </summary>
internal static class SessionMapper
{
	/// <summary>
	/// Перетворює агрегат у DTO.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <returns>DTO сесії.</returns>
	internal static SessionDto ToDto(Session session)
	{
		ArgumentNullException.ThrowIfNull(session);

		return new SessionDto(
			session.Id.Value,
			session.Data.UserId.Value,
			session.Data.ProjectId.Value,
			(long)session.Data.Provider,
			session.Data.Fingerprint.Value,
			session.Data.CreatedAt,
			session.Data.ExpiresAt);
	}
}
