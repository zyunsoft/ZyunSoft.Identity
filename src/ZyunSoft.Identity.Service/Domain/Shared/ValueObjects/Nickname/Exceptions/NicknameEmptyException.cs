using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;

/// <summary>
/// Нікнейм користувача не може бути порожнім або містити лише пробіли.
/// </summary>
public class NicknameEmptyException : DomainException;
