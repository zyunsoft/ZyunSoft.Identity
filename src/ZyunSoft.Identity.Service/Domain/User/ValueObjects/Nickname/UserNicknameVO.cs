using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;

namespace ZyunSoft.Identity.Service.Domain.User.ValueObjects.Nickname;

/// <summary>
/// Нікнейм користувача.
/// </summary>
public sealed record UserNicknameVO : NicknameVO
{
	/// <summary>
	/// Створює нікнейм користувача.
	/// </summary>
	/// <param name="value">Значення нікнейма.</param>
	public UserNicknameVO(string value) : base(value)
	{
	}
}
