using System.Globalization;
using System.Text.Json;

using Microsoft.Extensions.Options;

using StackExchange.Redis;

using ZyunSoft.Identity.Service.Features.Project.Translation.Persistence;
using ZyunSoft.Identity.Service.Platform.Cache;
using ZyunSoft.Identity.Service.Platform.Cache.Redis;

namespace ZyunSoft.Identity.Service.Features.Project.Persistence;

/// <summary>
/// Кеш для проєктів.
/// </summary>
internal sealed class ProjectCache(
	IConnectionMultiplexer connectionMultiplexer,
	JsonSerializerOptions jsonSerializerOptions,
	IOptions<CacheOptions> cacheOptions)
	: RedisCache<ProjectModel>(connectionMultiplexer, jsonSerializerOptions, cacheOptions)
{
	/// <summary>
	/// Знаходить модель проєкта за внутрішнім ідентифікатором.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> FindByIdAsync(long id, CancellationToken cancellationToken = default)
	{
		return GetModelAsync(ComposeIdKey(id), cancellationToken);
	}

	/// <summary>
	/// Знаходить модель проєкта за зовнішнім UUID.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Модель проєкта або null.</returns>
	internal Task<ProjectModel?> FindByExternalIdAsync(Guid externalId, CancellationToken cancellationToken = default)
	{
		return GetModelByAliasAsync(ComposeExternalIdKey(externalId), "projects:id:", cancellationToken);
	}

	/// <summary>
	/// Зберігає проєкт у кеші.
	/// </summary>
	/// <param name="model">Модель проєкта.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання збереження.</returns>
	internal async Task StoreAsync(ProjectModel model, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(model);

		await StoreEntityAsync(model, cancellationToken: cancellationToken);
	}

	/// <summary>
	/// Видаляє проєкт з кешу разом з alias-ключами.
	/// </summary>
	/// <param name="id">Внутрішній ідентифікатор проєкта.</param>
	/// <param name="cancellationToken">Токен скасування операції.</param>
	/// <returns>Завдання видалення.</returns>
	internal Task RemoveByIdAsync(long id, CancellationToken cancellationToken = default)
	{
		return RemoveModelAsync(ComposeIdKey(id), cancellationToken);
	}

	/// <summary>
	/// Перевіряє, чи збігаються поля проєкта.
	/// </summary>
	/// <param name="left">Модель з БД.</param>
	/// <param name="right">Дані для збереження.</param>
	/// <returns>true, якщо поля однакові.</returns>
	internal static bool AreProjectFieldsEqual(ProjectModel left, ProjectDataModel right)
	{
		ArgumentNullException.ThrowIfNull(left);
		ArgumentNullException.ThrowIfNull(right);

		return left.ExternalId == right.ExternalId
			&& left.OwnerId == right.OwnerId
			&& left.SecretHash == right.SecretHash
			&& left.RequiredProviders == right.RequiredProviders
			&& left.AuthCompletionType == right.AuthCompletionType
			&& left.AuthCompletionRedirectUrl == right.AuthCompletionRedirectUrl
			&& left.AuthCompletionSessionTerminationCallbackUrl == right.AuthCompletionSessionTerminationCallbackUrl
			&& left.AuthCompletionBrokerExchangeName == right.AuthCompletionBrokerExchangeName
			&& left.AuthCompletionBrokerRoutingKey == right.AuthCompletionBrokerRoutingKey;
	}

	/// <summary>
	/// Перевіряє, чи збігаються переклади проєкта.
	/// </summary>
	/// <param name="left">Переклади з БД.</param>
	/// <param name="right">Переклади для збереження.</param>
	/// <returns>true, якщо переклади однакові.</returns>
	internal static bool AreTranslationsEqual(
		IReadOnlyCollection<ProjectTranslationModel> left,
		IReadOnlyCollection<ProjectTranslationModel> right)
	{
		ArgumentNullException.ThrowIfNull(left);
		ArgumentNullException.ThrowIfNull(right);

		ProjectTranslationModel[] leftOrdered = [.. left.OrderBy(translation => translation.Language)];
		ProjectTranslationModel[] rightOrdered = [.. right.OrderBy(translation => translation.Language)];

		return leftOrdered.Length == rightOrdered.Length
			&& leftOrdered.Zip(rightOrdered).All(pair =>
				pair.First.Language == pair.Second.Language
				&& pair.First.Name == pair.Second.Name
				&& pair.First.Description == pair.Second.Description);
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
