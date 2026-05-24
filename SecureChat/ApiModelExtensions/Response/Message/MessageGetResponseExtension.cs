using Nockx.ApiModels.Response.Message;
using Nockx.Base.ClassExtensions;
using SecureChat.MessageCryptography;
using SecureChat.Util;

namespace SecureChat.ApiModelExtensions.Response.Message;

public static class MessageGetResponseExtension {
	public static Model.Message? DecryptToMessage(this MessageGetResponse response) {
		ReceivedEncryptedMessage encryptedMessage = new () {
			ChatId = response.ChatId,
			EncryptedKey = response.EncryptedKey,
			SenderKey = RsaKeyParametersExtension.FromBase64String(response.SenderKey),
			Signature = response.Signature,
			Text = response.Text,
			Timestamp = response.Timestamp
		};

		string? decryptedText = MessageCryptographer.Decrypt(encryptedMessage, Constants.PrivateKey);
		if (decryptedText is null)
			return null; // Just send null if the message is not legitimate

		return new Model.Message {
			Body = decryptedText,
			ChatId = response.ChatId,
			DisplayName = response.SenderDisplayName ?? response.SenderKey,
			Id = response.Id,
			Sender = response.SenderKey,
			Timestamp = response.Timestamp
		};
	}
}