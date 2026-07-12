using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.SharedKernel.ValueObjects.Nickname.Exceptions;

/// <summary>
/// Нікнейм користувача не може бути порожнім або містити лише пробіли.
/// </summary>
public class NicknameEmptyException : DomainException;
