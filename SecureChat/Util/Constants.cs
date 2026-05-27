using System.IO;
using System.Text.Json;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.OpenSsl;

namespace SecureChat.Util;

public static class Constants {
	public const string PrivateKeyFile = "private_key.pem";
	public const string PublicKeyFile = "public_key.pem";
	public const string ChatsFile = "chats.json";
	public const string SettingsFile = "settings.json";

	public const int KEY_SIZE_BITS = 2048;
	public const int KEY_SIZE_BYTES = KEY_SIZE_BITS / 8;
	public static readonly BigInteger KEY_EXPONENT = new ("10001", 16);
	
	public static readonly JsonSerializerOptions IgnoreCase = new () { PropertyNameCaseInsensitive = true };

	public static RsaKeyParameters PrivateKey {
		get {
			if (field is not null)
				return field;
			
			using StreamReader reader = File.OpenText(PrivateKeyFile);
			PemReader pemReader = new (reader);
			field = (RsaKeyParameters) ((AsymmetricCipherKeyPair) pemReader.ReadObject()).Private;

			return field;
		}
	}
}