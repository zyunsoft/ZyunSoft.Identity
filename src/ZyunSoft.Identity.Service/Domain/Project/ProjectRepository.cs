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
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public abstract Task<ProjectAggregate> GetByIdAsync(ProjectIdVO id);

	/// <summary>
	/// Отримує проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	public abstract Task<ProjectAggregate> GetByExternalIdAsync(ProjectExternalIdVO externalId);

	/// <summary>
	/// Знаходить проєкт за його унікальним ідентифікатором.
	/// </summary>
	/// <param name="id">Унікальний ідентифікатор проєкта.</param>
	/// <returns>Проєкт або null.</returns>
	public async Task<ProjectAggregate?> FindByIdAsync(ProjectIdVO id)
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
	public async Task<ProjectAggregate?> FindByExternalIdAsync(ProjectExternalIdVO externalId)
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
