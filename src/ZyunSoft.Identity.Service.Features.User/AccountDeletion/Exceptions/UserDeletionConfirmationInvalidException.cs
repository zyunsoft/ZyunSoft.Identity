using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.AccountDeletion.Exceptions;

/// <summary>
/// Виникає, коли введене ім'я не підтверджує видалення облікового запису.
/// </summary>
public sealed class UserDeletionConfirmationInvalidException : DomainException;
