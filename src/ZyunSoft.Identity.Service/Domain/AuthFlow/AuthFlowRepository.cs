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
	public abstract Task<AuthFlowAggregate> GetByIdAsync(AuthFlowIdVO id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Отримує auth flow за IP та проєктом.
	/// </summary>
	public abstract Task<AuthFlowAggregate> GetByIpAndProjectIdAsync(
		IpAddressVO ipAddress,
		ProjectIdVO projectId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить auth flow за ідентифікатором.
	/// </summary>
	public async Task<AuthFlowAggregate?> FindByIdAsync(AuthFlowIdVO id, CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByIdAsync(id, cancellationToken);
		}
		catch (AuthFlowNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Знаходить auth flow за IP та проєктом.
	/// </summary>
	public async Task<AuthFlowAggregate?> FindByIpAndProjectIdAsync(
		IpAddressVO ipAddress,
		ProjectIdVO projectId,
		CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByIpAndProjectIdAsync(ipAddress, projectId, cancellationToken);
		}
		catch (AuthFlowNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Зберігає auth flow.
	/// </summary>
	public abstract Task SaveAsync(AuthFlowAggregate authFlow, CancellationToken cancellationToken = default);

	/// <summary>
	/// Продовжує auth flow і зберігає зміни.
	/// </summary>
	public async Task RenewAsync(AuthFlowAggregate authFlow, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(authFlow);

		authFlow.Renew();
		await SaveAsync(authFlow, cancellationToken);
	}
}
