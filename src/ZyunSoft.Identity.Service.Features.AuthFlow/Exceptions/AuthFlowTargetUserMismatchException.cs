using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;

/// <summary>Виникає, коли адресний запит намагається підтвердити інший користувач.</summary>
public sealed class AuthFlowTargetUserMismatchException : DomainException;
