namespace ZyunSoft.Identity.Service.Application.Services;

/// <summary>
/// Сервіс створення фінгерпрінта зі значення.
/// </summary>
public interface IFingerprintService
{
	/// <summary>
	/// Створює фінгерпрінт зі значення.
	/// </summary>
	/// <param name="value">Значення для створення фінгерпрінта.</param>
	/// <returns>Фінгерпрінт значення.</returns>
	string Create(string value);
}
