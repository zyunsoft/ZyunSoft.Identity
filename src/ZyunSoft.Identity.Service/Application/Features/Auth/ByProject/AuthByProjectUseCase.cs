using ZyunSoft.Identity.Contracts.Features.Auth.ByProject;
using ZyunSoft.Identity.Service.Application.Mapping;
using ZyunSoft.Identity.Service.Domain.Auth.Services;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Project.Exceptions;
using ZyunSoft.Identity.Service.Domain.Project.ValueObjects.ProjectExternalId;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.ByProject;

/// <summary>
/// Use case автентифікації проєкта.
/// </summary>
public sealed class AuthByProjectUseCase(
	IProjectRepository projectRepository,
	IFingerprintService fingerprintService)
{
	/// <summary>
	/// Виконує автентифікацію проєкта.
	/// </summary>
	/// <param name="input">Вхідні дані автентифікації.</param>
	/// <returns>Результат автентифікації.</returns>
	public async Task<AuthByProjectResult> ExecuteAsync(AuthByProjectInput input)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectExternalId projectExternalId = new(input.ProjectUuid);
		ProjectAggregate project;

		try
		{
			project = await projectRepository.GetByExternalIdAsync(projectExternalId);
		}
		catch (ProjectNotFoundException)
		{
			return new AuthByProjectResult(false);
		}

		var fingerprint = fingerprintService.Create(input.Secret);
		var isAuthenticated = project.Fingerprint.Matches(fingerprint);

		return isAuthenticated
			? new AuthByProjectResult(true, ProjectMapper.ToDto(project))
			: new AuthByProjectResult(false);
	}
}
