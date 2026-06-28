namespace ZyunSoft.Identity.Service.Presentation.Razor.Models;

/// <summary>
/// Модель способу входу для Razor-подань.
/// </summary>
public sealed class SignInMethodViewModel
{
	/// <summary>
	/// Назва способу входу.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Іконка способу входу.
	/// </summary>
	public required string Icon { get; init; }

	/// <summary>
	/// Опис способу входу.
	/// </summary>
	public required string Description { get; init; }

	/// <summary>
	/// Ознака обов'язкового способу входу.
	/// </summary>
	public bool IsRequired { get; init; }

	/// <summary>
	/// Ознака підключеного способу входу.
	/// </summary>
	public bool IsConnected { get; init; }

	/// <summary>
	/// URL для переходу до способу входу.
	/// </summary>
	public string? Url { get; init; }
}
