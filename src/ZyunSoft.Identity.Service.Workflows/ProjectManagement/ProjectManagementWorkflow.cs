using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion;
using ZyunSoft.Identity.Service.Features.Project.Description;
using ZyunSoft.Identity.Service.Features.Project.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.Name;
using ZyunSoft.Identity.Service.Features.Project.RequiredProviders;
using ZyunSoft.Identity.Service.Features.Session;
using ZyunSoft.Identity.Service.Features.User;
using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;
using ZyunSoft.Identity.Service.Platform.Cryptography;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Pagination;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.SecretHash;

namespace ZyunSoft.Identity.Service.Workflows.ProjectManagement;

/// <summary>
/// Координує керування власними проєктами користувача.
/// </summary>
public sealed class ProjectManagementWorkflow(
	UserRepository userRepository,
	ProjectRepository projectRepository,
	SessionRepository sessionRepository,
	UserTotpAuthentication userTotpAuthentication)
{
	/// <summary>
	/// Повертає всі проєкти, що належать користувачу.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Власні проєкти користувача.</returns>
	public async Task<IReadOnlyCollection<Project>> GetOwnAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageProjectsAsync(userId, cancellationToken);
		return await projectRepository.FindByOwnerIdAsync(userId, cancellationToken);
	}

	/// <summary>
	/// Повертає власні проєкти разом з кількістю унікальних користувачів, які мають активні сесії.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Власні проєкти та їхнє поточне використання.</returns>
	public async Task<IReadOnlyCollection<OwnedProjectUsage>> GetOwnWithUsageAsync(
		UserId userId,
		CancellationToken cancellationToken = default)
	{
		IReadOnlyCollection<Project> projects = await GetOwnAsync(userId, cancellationToken);
		IReadOnlyDictionary<ProjectId, int> activeUsersByProjectId = await sessionRepository
			.CountActiveUsersByProjectIdsAsync([.. projects.Select(project => project.Id)], cancellationToken);
		return [.. projects.Select(project => new OwnedProjectUsage(project, activeUsersByProjectId.GetValueOrDefault(project.Id)))];
	}

	/// <summary>Повертає сторінку власних проєктів разом з активним використанням.</summary>
	public async Task<CursorPage<OwnedProjectUsage>> GetOwnWithUsagePageAsync(
		UserId userId,
		long? cursor,
		bool previous,
		int pageSize,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageProjectsAsync(userId, cancellationToken);
		CursorPage<Project> page = await projectRepository.FindPageByOwnerIdAsync(
			userId,
			cursor,
			previous,
			pageSize,
			cancellationToken);
		IReadOnlyDictionary<ProjectId, int> activeUsersByProjectId = await sessionRepository
			.CountActiveUsersByProjectIdsAsync([.. page.Items.Select(project => project.Id)], cancellationToken);
		return new CursorPage<OwnedProjectUsage>(
			[.. page.Items.Select(project => new OwnedProjectUsage(project, activeUsersByProjectId.GetValueOrDefault(project.Id)))],
			page.NextCursor,
			page.PreviousCursor);
	}

	/// <summary>
	/// Повертає власний проєкт за його ідентифікатором.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Власний проєкт.</returns>
	public async Task<Project> GetOwnAsync(
		UserId userId,
		ProjectId projectId,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageProjectsAsync(userId, cancellationToken);
		Project project = await projectRepository.GetByIdAsync(projectId, cancellationToken);
		EnsureOwner(project, userId);
		return project;
	}

	/// <summary>
	/// Повертає власний проєкт за його зовнішнім UUID ідентифікатором.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Власний проєкт.</returns>
	public async Task<Project> GetOwnByExternalIdAsync(
		UserId userId,
		ProjectExternalId externalId,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageProjectsAsync(userId, cancellationToken);
		Project project = await projectRepository.GetByExternalIdAsync(externalId, cancellationToken);
		EnsureOwner(project, userId);
		return project;
	}

	/// <summary>
	/// Створює новий проєкт користувача.
	/// </summary>
	/// <param name="userId">Ідентифікатор власника.</param>
	/// <param name="language">Мова початкового перекладу.</param>
	/// <param name="name">Назва проєкта.</param>
	/// <param name="description">Опис проєкта.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Створений проєкт та його одноразово показаний секрет.</returns>
	public async Task<CreatedProject> CreateAsync(
		UserId userId,
		Language language,
		ProjectName name,
		ProjectDescription description,
		CancellationToken cancellationToken = default)
	{
		await EnsureCanManageProjectsAsync(userId, cancellationToken);

		ProjectSecret secret = ProjectSecret.NewSecret();
		Project project = Project.Create(
			language,
			name,
			description,
			userId,
			new SecretHash(SecretHasher.Hash(secret.Value)),
			new ProjectRequiredProviders());
		ProjectId id = await projectRepository.SaveAsync(project, cancellationToken);

		return new CreatedProject(id, project.Data.ExternalId, secret);
	}

	/// <summary>
	/// Оновлює переклади власного проєкта.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="translations">Переклади для оновлення або додавання.</param>
	/// <param name="languagesToRemove">Мови перекладів для видалення.</param>
	/// <param name="requiredProviders">Обов'язкові провайдери проєкта.</param>
	/// <param name="authCompletion">Налаштування завершення успішної авторизації.</param>
	/// <param name="totpCode">Код TOTP, якщо двоетапну перевірку увімкнено.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання оновлення.</returns>
	public async Task UpdateAsync(
		UserId userId,
		ProjectId projectId,
		IReadOnlyCollection<ProjectTranslationUpdate> translations,
		IReadOnlyCollection<Language> languagesToRemove,
		ProjectRequiredProviders requiredProviders,
		ProjectAuthCompletion authCompletion,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(translations);
		ArgumentNullException.ThrowIfNull(languagesToRemove);

		Project project = await GetOwnAsync(userId, projectId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(userId, totpCode, cancellationToken);
		foreach (ProjectTranslationUpdate translation in translations)
		{
			project.Data.SetTranslation(translation.Language, translation.Name, translation.Description);
		}

		foreach (Language language in languagesToRemove.Except(translations.Select(translation => translation.Language)))
		{
			_ = project.Data.RemoveTranslation(language);
		}

		project.Data.UpdateRequiredProviders(requiredProviders);
		project.Data.UpdateAuthCompletion(authCompletion);
		_ = await projectRepository.SaveAsync(project, cancellationToken);
	}

	/// <summary>
	/// Видаляє власний проєкт.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="totpCode">Код TOTP, якщо двоетапну перевірку увімкнено.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання видалення.</returns>
	public async Task DeleteAsync(
		UserId userId,
		ProjectId projectId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		_ = await GetOwnAsync(userId, projectId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(userId, totpCode, cancellationToken);
		await projectRepository.DeleteAsync(projectId, cancellationToken);
	}

	/// <summary>
	/// Ротує секрет власного проєкта.
	/// </summary>
	/// <param name="userId">Ідентифікатор користувача.</param>
	/// <param name="projectId">Ідентифікатор проєкта.</param>
	/// <param name="totpCode">Код TOTP, якщо двоетапну перевірку увімкнено.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Новий секрет проєкта.</returns>
	public async Task<ProjectSecret> RotateSecretAsync(
		UserId userId,
		ProjectId projectId,
		string? totpCode,
		CancellationToken cancellationToken = default)
	{
		Project project = await GetOwnAsync(userId, projectId, cancellationToken);
		await userTotpAuthentication.VerifyForAuthenticationAsync(userId, totpCode, cancellationToken);
		ProjectSecret secret = ProjectSecret.NewSecret();
		project.Data.UpdateSecretHash(new SecretHash(SecretHasher.Hash(secret.Value)));
		_ = await projectRepository.SaveAsync(project, cancellationToken);
		return secret;
	}

	private async Task EnsureCanManageProjectsAsync(UserId userId, CancellationToken cancellationToken)
	{
		User user = await userRepository.GetByIdAsync(userId, cancellationToken);
		if (!user.Data.Permissions.CanManageProjects())
		{
			throw new UnauthorizedAccessException("Користувач не має права керувати проєктами.");
		}
	}

	private static void EnsureOwner(Project project, UserId userId)
	{
		if (project.Data.OwnerId != userId)
		{
			throw new ProjectNotFoundException();
		}
	}
}

/// <summary>
/// Результат створення проєкта.
/// </summary>
/// <param name="Id">Внутрішній ідентифікатор проєкта.</param>
/// <param name="ExternalId">Зовнішній UUID ідентифікатор проєкта.</param>
/// <param name="Secret">Секрет, який показується лише в момент створення.</param>
public sealed record CreatedProject(ProjectId Id, ProjectExternalId ExternalId, ProjectSecret Secret);

/// <summary>
/// Власний проєкт та кількість користувачів із активними сесіями.
/// </summary>
/// <param name="Project">Проєкт.</param>
/// <param name="ActiveUserCount">Кількість унікальних активних користувачів.</param>
public sealed record OwnedProjectUsage(Project Project, int ActiveUserCount);

/// <summary>
/// Значення одного локалізованого тексту проєкта.
/// </summary>
/// <param name="Language">Мова перекладу.</param>
/// <param name="Name">Назва проєкта.</param>
/// <param name="Description">Опис проєкта.</param>
public sealed record ProjectTranslationUpdate(Language Language, ProjectName Name, ProjectDescription Description);
