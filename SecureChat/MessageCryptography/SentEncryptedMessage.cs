namespace SecureChat.MessageCryptography;

public class SentEncryptedMessage {
	public required long Timestamp;
	public required string Text, Signature, PersonalEncryptedKey, ForeignEncryptedKey;
}