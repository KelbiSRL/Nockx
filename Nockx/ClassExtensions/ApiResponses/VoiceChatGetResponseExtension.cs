using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.ClassExtensions.ApiResponses;

public static class VoiceChatGetResponseExtension {
	public static async Task<VoiceChat?> ToVoiceChat(this VoiceChatGetResponse response, NockxKey privateKey, IEntityProvider<User> userProvider, CancellationToken cancellationToken = default) {
		User creator = await userProvider.GetByIdAsync(response.CreatorUserId, privateKey, cancellationToken: cancellationToken);
		
		VoiceChat voiceChat = new () {
			Id = response.Id,
			Creator = creator,
			OtherMembers = await Task.WhenAll(response.OtherMembers.Select(id => userProvider.GetByIdAsync(id, privateKey, cancellationToken: cancellationToken))),
			Key = privateKey.DecryptAesKey(Convert.FromBase64String(response.EncryptedKey)),
			ConnectedUsers = [.. await Task.WhenAll(response.ConnectedUsers.Select(id => userProvider.GetByIdAsync(id, privateKey, cancellationToken: cancellationToken)))],
			Timestamp = response.Timestamp
		};

		if (!voiceChat.Verify(response.CreatorSignature.ToCombinedSignature()))
			return null;
		
		voiceChat.ConnectedUsers.RemoveAll(u => voiceChat.VerifyJoin(response.JoinSignatures[u.Id].ToCombinedSignature(), u.PublicKey));
		
		return voiceChat;
	}
}