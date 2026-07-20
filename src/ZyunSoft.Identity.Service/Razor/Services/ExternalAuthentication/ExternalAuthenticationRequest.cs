namespace ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;

/// <summary>
/// Параметри безпечного переходу до OAuth-провайдера.
/// </summary>
internal sealed record ExternalAuthenticationRequest(string State, string CodeChallenge);
