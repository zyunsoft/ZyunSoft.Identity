using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZyunSoft.Identity.Service.Infrastructure.Serialization;

/// <summary>
/// JSON-конвертер для IPAddress, який серіалізує значення як рядок.
/// </summary>
internal sealed class IpAddressJsonConverter : JsonConverter<IPAddress>
{
	public override IPAddress Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		var value = reader.GetString();
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new JsonException("Значення IP-адреси порожнє.");
		}

		if (!IPAddress.TryParse(value, out IPAddress? ipAddress))
		{
			throw new JsonException("Значення IP-адреси некоректне.");
		}

		return ipAddress;
	}

	public override void Write(Utf8JsonWriter writer, IPAddress value, JsonSerializerOptions options)
	{
		ArgumentNullException.ThrowIfNull(value);
		writer.WriteStringValue(value.ToString());
	}
}
