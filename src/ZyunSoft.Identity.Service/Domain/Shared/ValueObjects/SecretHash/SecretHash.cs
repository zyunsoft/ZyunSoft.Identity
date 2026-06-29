using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SecretHash.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.SecretHash;

/// <summary>
/// Хеш секрету.
/// </summary>
public record SecretHash
{
	/// <summary>
	/// Нормалізоване значення хешу.
	/// </summary>
	public string Value { get; }

	/// <summary>
	/// Створює хеш секрету з валідацією.
	/// </summary>
	/// <param name="value">Рядкове значення хешу.</param>
	/// <exception cref="SecretHashEmptyException">Виникає, коли значення порожнє.</exception>
	public SecretHash(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new SecretHashEmptyException();
		}

		Value = value.Trim();
	}

	/// <summary>
	/// Повертає рядкове представлення хешу.
	/// </summary>
	/// <returns>Рядкове представлення хешу.</returns>
	public override string ToString()
	{
		return Value;
	}

	/// <summary>
	/// Перевіряє, чи збігається хеш з іншим значенням.
	/// </summary>
	/// <param name="secretHash">Рядкове значення хешу для порівняння.</param>
	/// <returns>True, якщо значення збігаються.</returns>
	public bool Matches(string secretHash)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(secretHash);

		return string.Equals(Value, secretHash, StringComparison.Ordinal);
	}
}
