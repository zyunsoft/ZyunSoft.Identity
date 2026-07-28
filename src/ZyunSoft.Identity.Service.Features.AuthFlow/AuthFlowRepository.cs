using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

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

	/// <summary>Отримує flow з блокуванням рядка до завершення поточної транзакції.</summary>
	/// <param name="id">Ідентифікатор flow.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Знайдений flow або null.</returns>
	public abstract Task<AuthFlow?> FindByIdForUpdateAsync(
		AuthFlowId id,
		CancellationToken cancellationToken = default);

	/// <summary>Зберігає flow.</summary>
	public abstract Task SaveAsync(
		AuthFlow flow,
		CancellationToken cancellationToken = default);

	/// <summary>Видаляє flow.</summary>
	public abstract Task DeleteAsync(
		AuthFlowId id,
		CancellationToken cancellationToken = default);

	/// <summary>Видаляє всі flow з минулим строком дії.</summary>
	/// <param name="now">Поточний момент часу.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task DeleteExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає прострочені flow для контрольованої очистки та доставки подій.</summary>
	public abstract Task<IReadOnlyCollection<AuthFlow>> GetExpiredAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає чинні адресні запити авторизації користувача.</summary>
	public abstract Task<IReadOnlyCollection<AuthFlow>> GetUserApprovalAsync(
		UserId userId,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає сторінку чинних адресних запитів авторизації користувача.</summary>
	public abstract Task<CursorPage<AuthFlow, Guid>> GetUserApprovalPageAsync(
		UserId userId,
		Guid? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default);

	/// <summary>Знаходить чинний адресний запит конкретного проєкта до користувача.</summary>
	public abstract Task<AuthFlow?> FindUserApprovalAsync(
		ProjectId projectId,
		UserId userId,
		CancellationToken cancellationToken = default);
}
