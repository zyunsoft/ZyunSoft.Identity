using ZyunSoft.Identity.ApiClient.Contracts.Features.Auth.ByProject;
using ZyunSoft.Identity.Service.Application.Mapping;
using ZyunSoft.Identity.Service.Domain.Auth.Services;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.ByProject;

/// <summary>
/// Use case автентифікації проєкта.
/// </summary>
public sealed class AuthByProjectUseCase(
	ProjectRepository projectRepository,
	IFingerprintService fingerprintService)
{
	/// <summary>
	/// Виконує автентифікацію проєкта.
	/// </summary>
	/// <param name="input">Вхідні дані автентифікації.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат автентифікації.</returns>
	public async Task<AuthByProjectResult> ExecuteAsync(
		AuthByProjectInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectExternalIdVO projectExternalId = new(input.ProjectExternalId);
		ProjectAggregate? project = await projectRepository.FindByExternalIdAsync(projectExternalId, cancellationToken);
		if (project is null)
		{
			return new AuthByProjectResult(false);
		}

		var fingerprint = fingerprintService.Create(input.Secret);
		var isAuthenticated = project.Fingerprint.Matches(fingerprint);

		return isAuthenticated
			? new AuthByProjectResult(true, ProjectMapper.ToDto(project, Language.Ukrainian))
			: new AuthByProjectResult(false);
	}
}
