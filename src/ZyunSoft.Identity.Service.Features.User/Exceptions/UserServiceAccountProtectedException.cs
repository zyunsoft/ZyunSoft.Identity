using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.Exceptions;

/// <summary>Виникає під час спроби змінити системний обліковий запис.</summary>
public sealed class UserServiceAccountProtectedException : DomainException;
