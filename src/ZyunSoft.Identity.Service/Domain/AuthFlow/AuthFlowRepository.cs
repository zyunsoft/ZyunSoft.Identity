using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow;

/// <summary>
/// Репозиторій для auth flow.
/// </summary>
public abstract class AuthFlowRepository
{
	/// <summary>
	/// Отримує auth flow за ідентифікатором.
	/// </summary>
	public async Task<AuthFlow> GetByIdAsync(AuthFlowId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByIdAsync(id, cancellationToken)
			?? throw new AuthFlowNotFoundException();
	}

	/// <summary>
	/// Отримує auth flow за IP та проєктом.
	/// </summary>
	public async Task<AuthFlow> GetByIpAndProjectIdAsync(
		IpAddress ipAddress,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(ipAddress);
		ArgumentNullException.ThrowIfNull(projectId);

		return await FindByIpAndProjectIdAsync(ipAddress, projectId, cancellationToken)
			?? throw new AuthFlowNotFoundException();
	}

	/// <summary>
	/// Знаходить auth flow за ідентифікатором.
	/// </summary>
	public abstract Task<AuthFlow?> FindByIdAsync(AuthFlowId id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить auth flow за IP та проєктом.
	/// </summary>
	public abstract Task<AuthFlow?> FindByIpAndProjectIdAsync(
		IpAddress ipAddress,
		ProjectId projectId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Зберігає дані auth flow.
	/// </summary>
	/// <param name="data">Дані auth flow.</param>
	/// <param name="id">Ідентифікатор auth flow, якщо він уже існує.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Ідентифікатор збереженого auth flow.</returns>
	public abstract Task<AuthFlowId> SaveAsync(
		AuthFlowData data,
		AuthFlowId? id = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Видаляє auth flow.
	/// </summary>
	public abstract Task DeleteAsync(AuthFlowId id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Продовжує auth flow і зберігає зміни.
	/// </summary>
	public async Task RenewAsync(AuthFlow authFlow, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		authFlow.Renew();
		_ = await SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);
	}
}
