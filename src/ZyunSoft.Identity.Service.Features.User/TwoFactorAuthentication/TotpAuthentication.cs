using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.DataProtection;

using ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication.Exceptions;

namespace ZyunSoft.Identity.Service.Features.User.TwoFactorAuthentication;

/// <summary>
/// Створює та перевіряє TOTP-коди користувача.
/// </summary>
public sealed class TotpAuthentication(IDataProtectionProvider dataProtectionProvider)
{
	private const string DataProtectionPurpose = "ZyunSoft.Identity.Service.User.Totp.v1";
	private const string Issuer = "Zyun ID";
	private const int SecretLength = 20;
	private const long TimeStepSeconds = 30;
	private const int AllowedTimeSteps = 1;

	/// <summary>
	/// Створює нові дані для підключення TOTP.
	/// </summary>
	/// <param name="accountName">Ім'я облікового запису.</param>
	/// <returns>Секрет і otpauth-посилання.</returns>
	public static TotpSetup CreateSetup(string accountName)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(accountName);

		var bytes = RandomNumberGenerator.GetBytes(SecretLength);
		var secret = ToBase32(bytes);
		return new TotpSetup(secret, CreateSetupUri(accountName, secret));
	}

	/// <summary>
	/// Створює otpauth-посилання для наявного секрету TOTP.
	/// </summary>
	/// <param name="accountName">Ім'я облікового запису.</param>
	/// <param name="secret">Секрет TOTP у Base32.</param>
	/// <returns>Посилання для застосунку-автентифікатора.</returns>
	public static Uri CreateSetupUri(string accountName, string secret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(accountName);
		ValidateSecret(secret);

		return new Uri(
			$"otpauth://totp/{Uri.EscapeDataString($"{Issuer}:{accountName}")}?secret={secret}&issuer={Uri.EscapeDataString(Issuer)}");
	}

	/// <summary>
	/// Захищає секрет TOTP перед збереженням.
	/// </summary>
	/// <param name="secret">Секрет TOTP у Base32.</param>
	/// <returns>Захищене значення секрету.</returns>
	public string ProtectSecret(string secret)
	{
		ValidateSecret(secret);
		return GetProtector().Protect(secret);
	}

	/// <summary>
	/// Перевіряє код для ще не збереженого секрету TOTP.
	/// </summary>
	/// <param name="secret">Секрет TOTP у Base32.</param>
	/// <param name="code">Одноразовий код.</param>
	/// <exception cref="TotpCodeInvalidException">Виникає, коли код не підходить.</exception>
	public static void Verify(string secret, TotpCode code)
	{
		ArgumentNullException.ThrowIfNull(code);
		byte[] secretBytes;
		try
		{
			secretBytes = DecodeBase32(secret);
		}
		catch (ArgumentException)
		{
			throw new TotpCodeInvalidException();
		}

		if (!IsCodeValid(secretBytes, code.Value, DateTimeOffset.UtcNow))
		{
			throw new TotpCodeInvalidException();
		}
	}

	/// <summary>
	/// Перевіряє код для захищеного секрету TOTP.
	/// </summary>
	/// <param name="protectedSecret">Захищений секрет TOTP.</param>
	/// <param name="code">Одноразовий код.</param>
	/// <exception cref="TotpCodeInvalidException">Виникає, коли код не підходить.</exception>
	public void VerifyProtected(string protectedSecret, TotpCode code)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(protectedSecret);
		Verify(GetProtector().Unprotect(protectedSecret), code);
	}

	private IDataProtector GetProtector()
	{
		return dataProtectionProvider.CreateProtector(DataProtectionPurpose);
	}

	private static bool IsCodeValid(byte[] secret, string actualCode, DateTimeOffset now)
	{
		var currentTimeStep = now.ToUnixTimeSeconds() / TimeStepSeconds;
		for (var offset = -AllowedTimeSteps; offset <= AllowedTimeSteps; offset++)
		{
			var expectedCode = CreateCode(secret, currentTimeStep + offset);
			if (CryptographicOperations.FixedTimeEquals(
				Encoding.UTF8.GetBytes(expectedCode),
				Encoding.UTF8.GetBytes(actualCode)))
			{
				return true;
			}
		}

		return false;
	}

	private static string CreateCode(byte[] secret, long timeStep)
	{
		Span<byte> counter = stackalloc byte[sizeof(long)];
		BinaryPrimitives.WriteInt64BigEndian(counter, timeStep);
#pragma warning disable CA5350 // TOTP uses HMAC-SHA-1 for compatibility with authenticator applications.
		var hash = HMACSHA1.HashData(secret, counter);
#pragma warning restore CA5350
		var offset = hash[^1] & 0x0F;
		var value = ((hash[offset] & 0x7F) << 24)
			| (hash[offset + 1] << 16)
			| (hash[offset + 2] << 8)
			| hash[offset + 3];
		return (value % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
	}

	private static void ValidateSecret(string secret)
	{
		_ = DecodeBase32(secret);
	}

	private static byte[] DecodeBase32(string secret)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(secret);
		var normalized = secret.Trim().TrimEnd('=').ToUpperInvariant();
		List<byte> output = new(normalized.Length * 5 / 8);
		var buffer = 0;
		var bitsInBuffer = 0;

		foreach (var character in normalized)
		{
			var value = character switch
			{
				>= 'A' and <= 'Z' => character - 'A',
				>= '2' and <= '7' => character - '2' + 26,
				_ => throw new ArgumentException("TOTP secret has an invalid Base32 format.", nameof(secret))
			};
			buffer = (buffer << 5) | value;
			bitsInBuffer += 5;
			if (bitsInBuffer < 8)
			{
				continue;
			}

			bitsInBuffer -= 8;
			output.Add((byte)(buffer >> bitsInBuffer));
			buffer &= (1 << bitsInBuffer) - 1;
		}

		if (output.Count == 0)
		{
			throw new ArgumentException("TOTP secret has an invalid Base32 format.", nameof(secret));
		}

		return [.. output];
	}

	private static string ToBase32(byte[] value)
	{
		const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
		StringBuilder builder = new(((value.Length * 8) + 4) / 5);
		var buffer = 0;
		var bitsInBuffer = 0;

		foreach (var currentByte in value)
		{
			buffer = (buffer << 8) | currentByte;
			bitsInBuffer += 8;
			while (bitsInBuffer >= 5)
			{
				bitsInBuffer -= 5;
				_ = builder.Append(alphabet[(buffer >> bitsInBuffer) & 0x1F]);
			}
		}

		if (bitsInBuffer > 0)
		{
			_ = builder.Append(alphabet[(buffer << (5 - bitsInBuffer)) & 0x1F]);
		}

		return builder.ToString();
	}
}
