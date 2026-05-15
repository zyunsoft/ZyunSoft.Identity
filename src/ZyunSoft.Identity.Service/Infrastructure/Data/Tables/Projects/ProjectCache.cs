using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Data.Shared;

namespace ZyunSoft.Identity.Service.Infrastructure.Data.Tables.Projects;

/// <summary>
/// Кеш для проєктів.
/// </summary>
internal sealed class ProjectCache(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<ProjectModel>(connectionMultiplexer, cacheOptions)
{
	/// <summary>
	/// Отримує модель проєкта за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> GetByIdAsync(long id)
	{
		var projectsIdKey = BuildProjectsIdKey(id);

		return GetModelAsync(projectsIdKey);
	}

	/// <summary>
	/// Отримує модель проєкта за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> GetByExternalIdAsync(Guid externalId)
	{
		var projectsExternalIdKey = BuildProjectsExternalIdKey(externalId);

		return GetModelByAliasAsync(projectsExternalIdKey, BuildProjectsIdKey);
	}

	/// <summary>
	/// Зберігає проєкт у кеші.
	/// </summary>
	/// <param name="model">Модель проєкта.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		var projectsIdKey = BuildProjectsIdKey(model.Id);
		var projectsExternalIdKey = BuildProjectsExternalIdKey(model.ExternalId);

		await Task.WhenAll(
			StoreModelAsync(projectsIdKey, model),
			StoreAliasAsync(projectsExternalIdKey, model.Id));
	}

	private string BuildProjectsIdKey(long id)
	{
		return ComposeKey($"projects:id:{id}");
	}

	private string BuildProjectsExternalIdKey(Guid externalId)
	{
		return ComposeKey($"projects:external-id:{externalId:D}".ToLowerInvariant());
	}
}
