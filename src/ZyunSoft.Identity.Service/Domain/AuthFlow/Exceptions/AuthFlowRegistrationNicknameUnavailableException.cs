using ZyunSoft.Identity.Service.Domain.Shared.Exceptions;

namespace ZyunSoft.Identity.Service.Domain.AuthFlow.Exceptions;

/// <summary>
/// Нікнейм недоступний для реєстрації.
/// </summary>
public sealed class AuthFlowRegistrationNicknameUnavailableException : DomainException;
