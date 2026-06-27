using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;
using ZyunSoft.Identity.Service.Application.Mapping;
using ZyunSoft.Identity.Service.Contracts.Features.Project.ByExternalId;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;

using DomainProject = ZyunSoft.Identity.Service.Domain.Project.Project;

namespace ZyunSoft.Identity.Service.Application.Features.Project.ByExternalId;

/// <summary>
/// Use case отримання проєкта за зовнішнім UUID ідентифікатором.
/// </summary>
public sealed class GetProjectByExternalIdUseCase(ProjectRepository projectRepository)
{
	/// <summary>
	/// Виконує отримання проєкта.
	/// </summary>
	/// <param name="input">Вхідні дані.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані проєкта.</returns>
	public async Task<GetProjectByExternalIdResult> ExecuteAsync(
		GetProjectByExternalIdInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectExternalId externalId = new(input.ExternalId);
		DomainProject project = await projectRepository.GetByExternalIdAsync(externalId, cancellationToken);
		ProjectDto projectDto = ProjectMapper.ToDto(project, Language.Ukrainian);

		return new GetProjectByExternalIdResult(projectDto);
	}
}
