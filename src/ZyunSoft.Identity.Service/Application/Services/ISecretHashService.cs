namespace ZyunSoft.Identity.Service.Application.Services;

/// <summary>
/// Сервіс створення хешу секрету зі значення.
/// </summary>
public interface ISecretHashService
{
	/// <summary>
	/// Створює хеш секрету зі значення.
	/// </summary>
	/// <param name="value">Значення для створення хешу секрету.</param>
	/// <returns>Хеш секрету.</returns>
	string Create(string value);
}
