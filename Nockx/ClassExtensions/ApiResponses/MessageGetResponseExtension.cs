using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.Message;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.ClassExtensions.ApiResponses;

public static class MessageGetResponseExtension {
	public static async Task<Message?> ToMessage(this MessageGetResponse response, NockxKey privateKey, IEntityProvider<Chat> chatProvider, IEntityProvider<User> userProvider, CancellationToken cancellationToken = default) {
		// TODO: fix the nullable chat and sender
		
		Message message = new () {
			Body = Encoding.UTF8.GetString(privateKey.DecryptBytes(new EncryptedKeyDataPair {
				EncryptedAesKey = Convert.FromBase64String(response.EncryptedKey),
				EncryptedData = Convert.FromBase64String(response.Text)
			})),
			Chat = await chatProvider.GetByIdAsync(response.ChatId, privateKey, cancellationToken: cancellationToken),
			Id = response.Id,
			Sender = await userProvider.GetByIdAsync(response.SenderId, privateKey, cancellationToken: cancellationToken),
			Timestamp = response.Timestamp
		};

		CombinedSignature combinedSignature = new () {
			RsaSignature = Convert.FromBase64String(response.SignatureRsa),
			MlDsaSignature = Convert.FromBase64String(response.SignatureMlDsa)
		};

		return message.Verify(combinedSignature) ? message : null;
	}
}