using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>
/// Нікнейм недоступний для реєстрації.
/// </summary>
public sealed class AuthFlowRegistrationNicknameUnavailableException : DomainException;
