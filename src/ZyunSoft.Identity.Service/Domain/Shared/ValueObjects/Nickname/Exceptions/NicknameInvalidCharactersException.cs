using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname.Exceptions;

/// <summary>
/// Нікнейм користувача містить недопустимі символи.
/// </summary>
public class NicknameInvalidCharactersException : DomainException;
