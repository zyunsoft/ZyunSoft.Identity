using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Project;
using ZyunSoft.Identity.Service.Application.Mapping;
using ZyunSoft.Identity.Service.Application.Services;
using ZyunSoft.Identity.Service.Contracts.Features.Auth.BySession;
using ZyunSoft.Identity.Service.Domain.Project;
using ZyunSoft.Identity.Service.Domain.Session;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectExternalId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SessionId;

using DomainProject = ZyunSoft.Identity.Service.Domain.Project.Project;
using DomainSession = ZyunSoft.Identity.Service.Domain.Session.Session;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.BySession;

/// <summary>
/// Use case внутрішньої автентифікації проєкта через сесію.
/// </summary>
public sealed class AuthBySessionUseCase(
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	IFingerprintService fingerprintService)
{
	/// <summary>
	/// Виконує автентифікацію проєкта через сесію.
	/// </summary>
	/// <param name="input">Вхідні дані.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат автентифікації.</returns>
	public async Task<AuthBySessionResult> ExecuteAsync(
		AuthBySessionInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		ProjectExternalId projectExternalId = new(input.ProjectExternalId);
		DomainProject? project = await projectRepository.FindByExternalIdAsync(projectExternalId, cancellationToken);
		if (project is null)
		{
			return new AuthBySessionResult(false);
		}

		var fingerprint = fingerprintService.Create(input.SessionCredentials.Secret);

		DomainSession? session = await sessionRepository.FindByIdAsync(
			new SessionId(input.SessionCredentials.Id),
			cancellationToken);

		if (session is null || !session.CanAuthenticateFor(project.Id, fingerprint))
		{
			return new AuthBySessionResult(false);
		}

		ProjectDto projectDto = ProjectMapper.ToDto(project, Language.Ukrainian);
		return new AuthBySessionResult(true, projectDto);
	}
}
