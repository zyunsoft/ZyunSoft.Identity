using ZyunSoft.Identity.Service.SharedKernel.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.NicknameReservation.Exceptions;

/// <summary>
/// Нікнейм уже зайнятий користувачем або активною резервацією.
/// </summary>
public sealed class UserNicknameTakenException : DomainException;
