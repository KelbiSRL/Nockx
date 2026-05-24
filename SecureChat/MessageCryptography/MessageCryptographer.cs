using System;
using System.Text;
using Nockx.Base;
using Org.BouncyCastle.Crypto.Parameters;

namespace SecureChat.MessageCryptography;

public static class MessageCryptographer {
	public static string? Decrypt(ReceivedEncryptedMessage encryptedMessage, RsaKeyParameters privateKey) {
		byte[] aesKey = Cryptography.DecryptAesKey(Convert.FromBase64String(encryptedMessage.EncryptedKey), privateKey);
		// TODO: check if this immediate AES decryption can cause issues with the padding oracle
		(byte[] plainBytes, int length) plainBytes = Cryptography.DecryptWithAes(Convert.FromBase64String(encryptedMessage.Text), aesKey);

		string text = Encoding.UTF8.GetString(plainBytes.plainBytes[..plainBytes.length]);
		return Cryptography.Verify($"{text}:{encryptedMessage.ChatId}:{encryptedMessage.Timestamp}", encryptedMessage.Signature, encryptedMessage.SenderKey, null, true) ? text : null;
	}

	public static SentEncryptedMessage Encrypt(string text, long chatId, RsaKeyParameters personalPublicKey, RsaKeyParameters foreignPublicKey, RsaKeyParameters privateKey) {
		byte[] aesKey = Cryptography.GenerateAesKey();
		byte[] plainBytes = Encoding.UTF8.GetBytes(text);
		byte[] cipherBytes = Cryptography.EncryptWithAes(plainBytes, plainBytes.Length, aesKey);

		byte[] personalEncryptedAesKey = Cryptography.EncryptAesKey(aesKey, personalPublicKey);
		byte[] foreignEncryptedAesKey = Cryptography.EncryptAesKey(aesKey, foreignPublicKey);
		
		long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

		return new SentEncryptedMessage {
			PersonalEncryptedKey = Convert.ToBase64String(personalEncryptedAesKey),
			ForeignEncryptedKey = Convert.ToBase64String(foreignEncryptedAesKey),
			Signature = Cryptography.Sign($"{text}:{chatId}:{timestamp}", privateKey),
			Text = Convert.ToBase64String(cipherBytes),
			Timestamp = timestamp
		};
	}
}