using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Cache;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Tables.Projects;

/// <summary>
/// Кеш для проєктів.
/// </summary>
internal sealed class ProjectCache(
	IConnectionMultiplexer connectionMultiplexer,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<ProjectModel>(connectionMultiplexer, cacheOptions)
{
	/// <summary>
	/// Знаходить модель проєкта за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> FindByIdAsync(long id)
	{
		var idKey = BuildProjectsIdKey(id);

		return GetModelAsync(idKey);
	}

	/// <summary>
	/// Знаходить модель проєкта за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> FindByExternalIdAsync(Guid externalId)
	{
		var externalIdKey = BuildProjectsExternalIdKey(externalId);

		return GetModelByAliasAsync(externalIdKey, "projects:id:");
	}

	/// <summary>
	/// Зберігає проєкт у кеші.
	/// </summary>
	/// <param name="model">Модель проєкта.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		var idKey = BuildProjectsIdKey(model.Id);
		var externalIdKey = BuildProjectsExternalIdKey(model.ExternalId);

		await Task.WhenAll(
			StoreModelAsync(idKey, model),
			StoreAliasAsync(externalIdKey, model.Id));
	}

	private string BuildProjectsIdKey(long id)
	{
		return ComposeKey("projects:id:") + id.ToString(CultureInfo.InvariantCulture);
	}

	private string BuildProjectsExternalIdKey(Guid externalId)
	{
		return ComposeKey($"projects:external-id:{externalId:D}".ToLowerInvariant());
	}
}
