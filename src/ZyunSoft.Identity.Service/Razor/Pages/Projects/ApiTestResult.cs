namespace ZyunSoft.Identity.Service.Razor.Pages.Projects;

/// <summary>Результат тестового виклику API, придатний для відображення в інтерфейсі.</summary>
internal sealed record ApiTestResult(bool IsSuccess, int? StatusCode, object? Value, string? ErrorCode = null);
