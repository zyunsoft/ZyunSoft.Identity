using System.Globalization;

namespace ZyunSoft.Identity.Service.Platform.Time;

/// <summary>Перетворює час для відображення користувачам у часовому поясі Києва.</summary>
public static class KyivTime
{
	private static readonly TimeZoneInfo Zone = GetZone();

	/// <summary>Перетворює момент часу до київського часового поясу.</summary>
	public static DateTimeOffset Convert(DateTimeOffset value)
	{
		return TimeZoneInfo.ConvertTime(value, Zone);
	}

	/// <summary>Форматує момент часу в київському часовому поясі.</summary>
	public static string Format(DateTimeOffset value, string format)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(format);
		return Convert(value).ToString(format, CultureInfo.CurrentCulture);
	}

	private static TimeZoneInfo GetZone()
	{
		try
		{
			return TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv");
		}
		catch (TimeZoneNotFoundException)
		{
			return TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");
		}
	}
}
