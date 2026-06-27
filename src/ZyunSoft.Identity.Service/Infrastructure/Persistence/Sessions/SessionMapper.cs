using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Fingerprint;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Sessions;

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
	internal static Session ToDomain(SessionModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return new Session(
			new SessionId(model.Id),
			new SessionData(
				new UserId(model.UserId),
				new ProjectId(model.ProjectId),
				(Provider)model.Provider,
				new Fingerprint(model.Fingerprint),
				model.CreatedAt,
				model.ExpiresAt));
	}

	/// <summary>
	/// Перетворює доменний агрегат у модель.
	/// </summary>
	/// <param name="data">Дані сесії.</param>
	/// <param name="id">Ідентифікатор сесії, якщо він уже існує.</param>
	/// <returns>Модель для persistence.</returns>
	internal static SessionModel ToModel(SessionData data, SessionId? id = null)
	{
		ArgumentNullException.ThrowIfNull(data);

		return new SessionModel
		{
			Id = (id ?? SessionId.NewId()).Value,
			UserId = data.UserId.Value,
			ProjectId = data.ProjectId.Value,
			Provider = (long)data.Provider,
			Fingerprint = data.Fingerprint.Value,
			CreatedAt = data.CreatedAt,
			ExpiresAt = data.ExpiresAt
		};
	}

	internal static SessionModel ToModel(Session session)
	{
		ArgumentNullException.ThrowIfNull(session);
		return ToModel(session.Data, session.Id);
	}
}
