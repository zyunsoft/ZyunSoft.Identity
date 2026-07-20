using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Features.Session.Persistence;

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
		DateTimeOffset lastRenewedAt = model.LastRenewedAt < model.CreatedAt
			? model.CreatedAt
			: model.LastRenewedAt;

		return new Session(
			new SessionId(model.Id),
			new SessionData(
				new UserId(model.UserId),
				new ProjectId(model.ProjectId),
				(Provider)model.Provider,
				new IpAddress(model.IpAddress),
				new SecretHash(model.SecretHash),
				model.CreatedAt,
				lastRenewedAt,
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
			IpAddress = data.IpAddress.ToString(),
			SecretHash = data.SecretHash.Value,
			CreatedAt = data.CreatedAt,
			LastRenewedAt = data.LastRenewedAt,
			ExpiresAt = data.ExpiresAt
		};
	}

	internal static SessionModel ToModel(Session session)
	{
		ArgumentNullException.ThrowIfNull(session);
		return ToModel(session.Data, session.Id);
	}
}
