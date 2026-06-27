using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;
using ZyunSoft.Identity.Service.Application.Mapping;
using ZyunSoft.Identity.Service.Contracts.Features.Project.ById;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

using DomainProject = ZyunSoft.Identity.Service.Domain.Project.Project;

namespace ZyunSoft.Identity.Service.Application.Features.Project.ById;

/// <summary>
/// Use case отримання проєкта за внутрішнім ідентифікатором.
/// </summary>
public sealed class GetProjectByIdUseCase(ProjectRepository projectRepository)
{
	/// <summary>
	/// Виконує отримання проєкта.
	/// </summary>
	/// <param name="input">Вхідні дані.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані проєкта.</returns>
	public async Task<GetProjectByIdResult> ExecuteAsync(
		GetProjectByIdInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectId projectId = new(input.Id);
		DomainProject project = await projectRepository.GetByIdAsync(projectId, cancellationToken);
		ProjectDto projectDto = ProjectMapper.ToDto(project, Language.Ukrainian);

		return new GetProjectByIdResult(projectDto);
	}
}
