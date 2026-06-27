using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

namespace ZyunSoft.Identity.Service.Domain.Project;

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
}
