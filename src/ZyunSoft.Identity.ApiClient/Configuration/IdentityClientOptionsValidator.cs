namespace ZyunSoft.Identity.ApiClient.Configuration;

/// <summary>
/// Перевіряє налаштування підключення API-клієнта.
/// </summary>
internal static class IdentityClientOptionsValidator
{
	internal static void Validate(IdentityClientOptions options)
	{
		ArgumentNullException.ThrowIfNull(options);
		if (options.BaseAddress is null || !options.BaseAddress.IsAbsoluteUri)
		{
			throw new InvalidOperationException("Базова адреса Identity має бути абсолютним URI.");
		}

		if (options.ProjectExternalId == Guid.Empty)
		{
			throw new InvalidOperationException("Зовнішній ідентифікатор проєкта не налаштовано.");
		}

		if (string.IsNullOrWhiteSpace(options.ProjectSecret))
		{
			throw new InvalidOperationException("Секрет проєкта не налаштовано.");
		}
	}
}
