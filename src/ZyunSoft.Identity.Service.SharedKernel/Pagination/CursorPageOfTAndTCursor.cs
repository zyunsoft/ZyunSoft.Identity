namespace ZyunSoft.Identity.Service.SharedKernel.Pagination;

/// <summary>
/// Сторінка результатів курсорної пагінації.
/// </summary>
/// <typeparam name="T">Тип елементів сторінки.</typeparam>
/// <typeparam name="TCursor">Тип курсору.</typeparam>
/// <param name="Items">Елементи поточної сторінки.</param>
/// <param name="NextCursor">Курсор для наступної сторінки або <see langword="null"/>.</param>
/// <param name="PreviousCursor">Курсор для попередньої сторінки або <see langword="null"/>.</param>
public sealed record CursorPage<T, TCursor>(
	IReadOnlyCollection<T> Items,
	TCursor? NextCursor,
	TCursor? PreviousCursor)
	where TCursor : struct;
