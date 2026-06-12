using System.Globalization;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Infrastructure.Cache;
using ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects.Models;

namespace ZyunSoft.Identity.Service.Infrastructure.Persistence.Projects;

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
	internal Task<ProjectModel?> FindByIdAsync(long id, CancellationToken cancellationToken = default)
	{
		return GetModelAsync(ComposeIdKey(id), cancellationToken);
	}

	/// <summary>
	/// Знаходить модель проєкта за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> FindByExternalIdAsync(Guid externalId, CancellationToken cancellationToken = default)
	{
		return GetModelByAliasAsync(ComposeExternalIdKey(externalId), "projects:id:", cancellationToken);
	}

	/// <summary>
	/// Зберігає проєкт у кеші.
	/// </summary>
	/// <param name="model">Модель проєкта.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(ProjectModel model, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(model);

		await StoreEntityAsync(model, cancellationToken: cancellationToken);
	}

	private string ComposeIdKey(long id)
	{
		return ComposeKey("projects:id:") + id.ToString(CultureInfo.InvariantCulture);
	}

	private string ComposeExternalIdKey(Guid externalId)
	{
		return ComposeKey($"projects:external-id:{externalId:D}".ToLowerInvariant());
	}

	protected override string? GetAliasValue(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return model.Id.ToString(CultureInfo.InvariantCulture);
	}

	protected override IEnumerable<string> GetAliases(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return [ComposeExternalIdKey(model.ExternalId)];
	}

	protected override string GetModelKey(ProjectModel model)
	{
		ArgumentNullException.ThrowIfNull(model);

		return ComposeIdKey(model.Id);
	}
}
