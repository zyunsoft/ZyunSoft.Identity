using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect.Exceptions;

/// <summary>
/// Callback URL для завершення авторизації некоректний.
/// </summary>
public sealed class ProjectAuthCompletionRedirectUrlInvalidException : DomainException;
