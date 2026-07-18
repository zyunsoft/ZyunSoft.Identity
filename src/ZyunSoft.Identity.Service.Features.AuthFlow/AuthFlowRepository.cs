using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;

namespace ZyunSoft.Identity.Service.Features.AuthFlow;

/// <summary>
/// Сховище auth flow.
/// </summary>
public abstract class AuthFlowRepository
{
	/// <summary>Отримує flow за ідентифікатором або кидає доменну помилку.</summary>
	public async Task<AuthFlow> GetByIdAsync(
		AuthFlowId id,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByIdAsync(id, cancellationToken)
			?? throw new AuthFlowNotFoundException();
	}

	/// <summary>Знаходить flow за ідентифікатором.</summary>
	public abstract Task<AuthFlow?> FindByIdAsync(
		AuthFlowId id,
		CancellationToken cancellationToken = default);

	/// <summary>Знаходить flow за IP-адресою та проєктом.</summary>
	public abstract Task<AuthFlow?> FindByIpAndProjectIdAsync(
		IpAddress ipAddress,
		ProjectId projectId,
		CancellationToken cancellationToken = default);

	/// <summary>Зберігає flow.</summary>
	public abstract Task SaveAsync(
		AuthFlow flow,
		CancellationToken cancellationToken = default);

	/// <summary>Видаляє flow.</summary>
	public abstract Task DeleteAsync(
		AuthFlowId id,
		CancellationToken cancellationToken = default);
}
