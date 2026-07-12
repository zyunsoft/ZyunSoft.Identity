namespace ZyunSoft.Identity.Service.Platform.Cryptography.Hashing;

/// <summary>
/// Сервіс створення хешу секрету зі значення.
/// </summary>
public interface ISecretHasher
{
	/// <summary>
	/// Створює хеш секрету зі значення.
	/// </summary>
	/// <param name="value">Значення для створення хешу секрету.</param>
	/// <returns>Хеш секрету.</returns>
	string Hash(string value);
}
