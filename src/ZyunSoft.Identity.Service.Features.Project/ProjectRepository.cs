using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

namespace ZyunSoft.Identity.Service.Features.Project;

/// <summary>
/// Репозиторій для керування проєктами.
/// </summary>
public abstract class ProjectRepository
{
	/// <summary>
	/// Отримує проєкт за його унікальним ідентифікатором.
	/// </summary>
	/// <param name="id">Унікальний ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public async Task<Project> GetByIdAsync(ProjectId id, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(id);

		return await FindByIdAsync(id, cancellationToken)
			?? throw new ProjectNotFoundException();
	}

	/// <summary>
	/// Отримує проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public async Task<Project> GetByExternalIdAsync(
		ProjectExternalId externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalId);

		return await FindByExternalIdAsync(externalId, cancellationToken)
			?? throw new ProjectNotFoundException();
	}

	/// <summary>
	/// Знаходить проєкт за його унікальним ідентифікатором.
	/// </summary>
	/// <param name="id">Унікальний ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт або null.</returns>
	public abstract Task<Project?> FindByIdAsync(ProjectId id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт або null.</returns>
	public abstract Task<Project?> FindByExternalIdAsync(
		ProjectExternalId externalId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Повертає всі проєкти конкретного власника.
	/// </summary>
	/// <param name="ownerId">Ідентифікатор власника.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкти власника.</returns>
	public abstract Task<IReadOnlyCollection<Project>> FindByOwnerIdAsync(
		UserId ownerId,
		CancellationToken cancellationToken = default);

	/// <summary>Повертає сторінку проєктів власника за курсором внутрішнього ідентифікатора.</summary>
	public abstract Task<CursorPage<Project>> FindPageByOwnerIdAsync(
		UserId ownerId,
		long? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Перевіряє, чи має користувач хоча б один власний проєкт.
	/// </summary>
	/// <param name="ownerId">Ідентифікатор власника.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns><see langword="true"/>, якщо власний проєкт існує.</returns>
	public abstract Task<bool> HasAnyByOwnerIdAsync(
		UserId ownerId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Зберігає агрегат проєкта.
	/// </summary>
	/// <param name="project">Агрегат проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Внутрішній ідентифікатор збереженого проєкта.</returns>
	public Task<ProjectId> SaveAsync(Project project, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(project);

		ProjectId? id = project.Id.IsNew ? null : project.Id;
		return SaveAsync(project.Data, id, cancellationToken);
	}

	/// <summary>
	/// Зберігає дані проєкта.
	/// </summary>
	/// <param name="data">Дані проєкта.</param>
	/// <param name="id">Внутрішній ідентифікатор проєкта, якщо він уже існує.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Внутрішній ідентифікатор збереженого проєкта.</returns>
	public abstract Task<ProjectId> SaveAsync(
		ProjectData data,
		ProjectId? id = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Видаляє проєкт за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	public abstract Task DeleteAsync(ProjectId id, CancellationToken cancellationToken = default);
}
