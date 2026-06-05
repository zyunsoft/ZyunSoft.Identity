using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Sessions;

/// <summary>
/// Мапер сесій для persistence-рівня.
/// </summary>
internal static class SessionMapper
{
	/// <summary>
	/// Перетворює модель у доменний агрегат.
	/// </summary>
	/// <param name="model">Модель сесії.</param>
	/// <returns>Доменний агрегат.</returns>
	internal static SessionAggregate ToDomain(SessionModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new SessionAggregate(
			new SessionIdVO(model.Id),
			new UserIdVO(model.UserId),
			new ProjectIdVO(model.ProjectId),
			(Provider)model.Provider,
			new FingerprintVO(model.Fingerprint),
			model.CreatedAt,
			model.ExpiresAt);
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель.
	/// </summary>
	/// <param name="session">Агрегат сесії.</param>
	/// <returns>Модель для persistence.</returns>
	internal static SessionModel ToModel(SessionAggregate session)
	{
		ArgumentNullException.ThrowIfNull(session);

		return new SessionModel
		{
			Id = session.Id.Value,
			UserId = session.UserId.Value,
			ProjectId = session.ProjectId.Value,
			Provider = (long)session.Provider,
			Fingerprint = session.Fingerprint.Value,
			CreatedAt = session.CreatedAt,
			ExpiresAt = session.ExpiresAt
		};
	}
}
