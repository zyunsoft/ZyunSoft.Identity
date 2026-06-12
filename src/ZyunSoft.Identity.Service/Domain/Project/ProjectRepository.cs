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
	public abstract Task<ProjectAggregate> GetByIdAsync(ProjectIdVO id, CancellationToken cancellationToken = default);

	/// <summary>
	/// Отримує проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public abstract Task<ProjectAggregate> GetByExternalIdAsync(
		ProjectExternalIdVO externalId,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Знаходить проєкт за його унікальним ідентифікатором.
	/// </summary>
	/// <param name="id">Унікальний ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт або null.</returns>
	public async Task<ProjectAggregate?> FindByIdAsync(ProjectIdVO id, CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByIdAsync(id, cancellationToken);
		}
		catch (ProjectNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Знаходить проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Проєкт або null.</returns>
	public async Task<ProjectAggregate?> FindByExternalIdAsync(
		ProjectExternalIdVO externalId,
		CancellationToken cancellationToken = default)
	{
		try
		{
			return await GetByExternalIdAsync(externalId, cancellationToken);
		}
		catch (ProjectNotFoundException)
		{
			return null;
		}
	}

	/// <summary>
	/// Зберігає проєкт у репозиторії.
	/// </summary>
	/// <param name="project">Проєкт для збереження.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання збереження проєкта.</returns>
	public abstract Task SaveAsync(ProjectAggregate project, CancellationToken cancellationToken = default);
}
