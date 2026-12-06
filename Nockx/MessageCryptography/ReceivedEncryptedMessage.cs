using Org.BouncyCastle.Crypto.Parameters;

namespace Nockx.MessageCryptography;

public class ReceivedEncryptedMessage {
	public required long ChatId, Timestamp;
	public required string Text, Signature, EncryptedKey;
	public required RsaKeyParameters SenderKey;
}