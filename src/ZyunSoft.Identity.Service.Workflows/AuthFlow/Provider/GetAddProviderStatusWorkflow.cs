using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;

using AuthenticationProvider = ZyunSoft.Identity.Service.SharedKernel.Enums.Provider;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;

/// <summary>
/// Повертає стан способів входу для кроку додавання провайдера.
/// </summary>
public sealed class GetAddProviderStatusWorkflow(
	ProjectRepository projectRepository,
	UserRepository userRepository)
{
	/// <summary>
	/// Визначає обов'язкові та вже підключені провайдери.
	/// </summary>
	/// <param name="projectId">Ідентифікатор проєкту.</param>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Стан способів входу.</returns>
	public async Task<AddProviderStatus> ExecuteAsync(
		ProjectId projectId,
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(projectId);
		ArgumentNullException.ThrowIfNull(userId);

		Project project = await projectRepository.GetByIdAsync(projectId, cancellationToken);
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);

		return new AddProviderStatus(
			project.Data.RequiredProviders.Value,
			user.Data.ToProviderMask());
	}
}

/// <summary>
/// Дані відображення способів входу для кроку додавання провайдера.
/// </summary>
public sealed record AddProviderStatus(
	AuthenticationProvider RequiredProviders,
	AuthenticationProvider ConnectedProviders);
