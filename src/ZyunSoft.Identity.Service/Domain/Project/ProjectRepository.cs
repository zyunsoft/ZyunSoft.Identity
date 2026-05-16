using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectId;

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
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public abstract Task<ProjectAggregate> GetByIdAsync(ProjectId id);

	/// <summary>
	/// Отримує проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public abstract Task<ProjectAggregate> GetByExternalIdAsync(ProjectExternalId externalId);

	/// <summary>
	/// Знаходить проєкт за його унікальним ідентифікатором.
	/// </summary>
	/// <param name="id">Унікальний ідентифікатор проєкта.</param>
	/// <returns>Проєкт або null.</returns>
	public async Task<ProjectAggregate?> FindByIdAsync(ProjectId id)
	{
		try
		{
			return await GetByIdAsync(id);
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
	/// <returns>Проєкт або null.</returns>
	public async Task<ProjectAggregate?> FindByExternalIdAsync(ProjectExternalId externalId)
	{
		try
		{
			return await GetByExternalIdAsync(externalId);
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
	/// <returns>Завдання збереження проєкта.</returns>
	public abstract Task SaveAsync(ProjectAggregate project);
}
