using ZyunSoft.Identity.ApiClient.Contracts.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Application.Features.AuthFlow.Upsert;
using ZyunSoft.Identity.Service.Application.Features.Project.ByExternalId;
using ZyunSoft.Identity.Service.Contracts.Features.Auth.Page;
using ZyunSoft.Identity.Service.Contracts.Features.Project.ByExternalId;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProjectId;

using DomainAuthFlow = ZyunSoft.Identity.Service.Domain.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Application.Features.Auth.Page;

/// <summary>
/// Use case резолву контексту auth-сторінки.
/// </summary>
public sealed class ResolveAuthPageContextUseCase(
	AuthFlowRepository authFlowRepository,
	AuthFlowUpsertUseCase authFlowUpsertUseCase,
	GetProjectByExternalIdUseCase getProjectByExternalIdUseCase)
{
	/// <summary>
	/// Резолвить контекст auth-сторінки.
	/// </summary>
	/// <param name="input">Вхідні дані.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Контекст auth-сторінки.</returns>
	public async Task<ResolveAuthPageContextResult> ExecuteAsync(
		ResolveAuthPageContextInput input,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(input);

		if (input.AuthFlowId is not null)
		{
			return await ResolveByAuthFlowIdAsync(input, cancellationToken);
		}

		return await ResolveByProjectAndIpAsync(input, cancellationToken);
	}

	private async Task<ResolveAuthPageContextResult> ResolveByAuthFlowIdAsync(
		ResolveAuthPageContextInput input,
		CancellationToken cancellationToken)
	{
		GetProjectByExternalIdResult projectResult = await getProjectByExternalIdUseCase.ExecuteAsync(
			new GetProjectByExternalIdInput(input.ProjectExternalId),
			cancellationToken);

		try
		{
			AuthFlowId authFlowId = new(input.AuthFlowId!.Value);
			DomainAuthFlow authFlow = await authFlowRepository.GetByIdAsync(authFlowId, cancellationToken);

			if (authFlow.Data.ProjectId.Value != projectResult.Project.Id)
			{
				return await ResolveMissingAuthFlowAsync(input, projectResult, cancellationToken);
			}

			return new ResolveAuthPageContextResult(
				projectResult.Project,
				authFlow.Id.Value,
				authFlow.Data.Type,
				authFlow.Data.Status,
				authFlow.Data.Nickname?.Value,
				false);
		}
		catch (AuthFlowNotFoundException)
		{
			return await ResolveMissingAuthFlowAsync(input, projectResult, cancellationToken);
		}
	}

	private async Task<ResolveAuthPageContextResult> ResolveMissingAuthFlowAsync(
		ResolveAuthPageContextInput input,
		GetProjectByExternalIdResult projectResult,
		CancellationToken cancellationToken)
	{
		if (!input.CanCreateMissingAuthFlow)
		{
			return new ResolveAuthPageContextResult(
				projectResult.Project,
				null,
				null,
				null,
				null,
				true);
		}

		var currentIpAddress = input.ClientIpAddress ?? string.Empty;

		AuthFlowUpsertResult upsertResult = await authFlowUpsertUseCase.ExecuteAsync(
			new AuthFlowUpsertAuthenticationInput(
				projectResult.Project.Id,
				currentIpAddress),
			cancellationToken);

		DomainAuthFlow authFlow = await authFlowRepository.GetByIdAsync(
			new AuthFlowId(upsertResult.AuthFlowId),
			cancellationToken);

		return new ResolveAuthPageContextResult(
			projectResult.Project,
				authFlow.Id.Value,
				authFlow.Data.Type,
				authFlow.Data.Status,
				authFlow.Data.Nickname?.Value,
				false);
	}

	private async Task<ResolveAuthPageContextResult> ResolveByProjectAndIpAsync(
		ResolveAuthPageContextInput input,
		CancellationToken cancellationToken)
	{
		GetProjectByExternalIdResult projectResult = await getProjectByExternalIdUseCase.ExecuteAsync(
			new GetProjectByExternalIdInput(input.ProjectExternalId),
			cancellationToken);

		Guid? authFlowId = null;
		AuthFlowType? authFlowType = null;
		AuthFlowStatus? authFlowStatus = null;
		string? nickname = null;

		if (!string.IsNullOrWhiteSpace(input.ClientIpAddress))
		{
			ProjectId projectId = new(projectResult.Project.Id);
			IpAddress ipAddress = new(input.ClientIpAddress);

			DomainAuthFlow? authFlow = await authFlowRepository.FindByIpAndProjectIdAsync(
				ipAddress,
				projectId,
				cancellationToken);

			if (authFlow is not null)
			{
				authFlowId = authFlow.Id.Value;
				authFlowType = authFlow.Data.Type;
				authFlowStatus = authFlow.Data.Status;
				nickname = authFlow.Data.Nickname?.Value;
			}
		}

		if (authFlowId is null)
		{
			if (!input.CanCreateMissingAuthFlow)
			{
				return new ResolveAuthPageContextResult(
					projectResult.Project,
					null,
					null,
					null,
					null,
					true);
			}

			AuthFlowUpsertResult upsertResult = await authFlowUpsertUseCase.ExecuteAsync(
				new AuthFlowUpsertAuthenticationInput(
					projectResult.Project.Id,
					input.ClientIpAddress ?? string.Empty),
				cancellationToken);

			DomainAuthFlow authFlow = await authFlowRepository.GetByIdAsync(
				new AuthFlowId(upsertResult.AuthFlowId),
				cancellationToken);

			authFlowId = authFlow.Id.Value;
			authFlowType = authFlow.Data.Type;
			authFlowStatus = authFlow.Data.Status;
			nickname = authFlow.Data.Nickname?.Value;
		}

		return new ResolveAuthPageContextResult(
			projectResult.Project,
			authFlowId,
			authFlowType,
			authFlowStatus,
			nickname,
			false);
	}
}
