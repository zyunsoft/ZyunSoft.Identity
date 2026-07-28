namespace ZyunSoft.Identity.Service.SharedKernel.Pagination;

/// <summary>
/// Сторінка результатів курсорної пагінації за внутрішнім ідентифікатором.
/// </summary>
/// <typeparam name="T">Тип елементів сторінки.</typeparam>
/// <param name="Items">Елементи поточної сторінки.</param>
/// <param name="NextCursor">Курсор для наступної сторінки або <see langword="null"/>.</param>
/// <param name="PreviousCursor">Курсор для попередньої сторінки або <see langword="null"/>.</param>
public sealed record CursorPage<T>(
	IReadOnlyCollection<T> Items,
	long? NextCursor,
	long? PreviousCursor);
