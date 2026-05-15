using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectId;

namespace ZyunSoft.Identity.Service.Domain.Project;

/// <summary>
/// Репозиторій для керування проєктами.
/// </summary>
public interface IProjectRepository
{
	/// <summary>
	/// Отримує проєкт за його унікальним ідентифікатором.
	/// </summary>
	/// <param name="id">Унікальний ідентифікатор проєкта.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	Task<ProjectAggregate> GetByIdAsync(ProjectId id);

	/// <summary>
	/// Отримує проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <returns>Проєкт.</returns>
	/// <exception cref="ProjectNotFoundException">Виникає, коли проєкт не знайдено.</exception>
	Task<ProjectAggregate> GetByExternalIdAsync(ProjectExternalId externalId);

	/// <summary>
	/// Зберігає проєкт у репозиторії.
	/// </summary>
	/// <param name="project">Проєкт для збереження.</param>
	/// <returns>Завдання збереження проєкта.</returns>
	Task SaveAsync(ProjectAggregate project);
}
