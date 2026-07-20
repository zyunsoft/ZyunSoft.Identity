using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;

/// <summary>
/// Виникає, коли користувач має власні проєкти, які не можна залишити без власника.
/// </summary>
public sealed class UserOwnsProjectsException : DomainException;
