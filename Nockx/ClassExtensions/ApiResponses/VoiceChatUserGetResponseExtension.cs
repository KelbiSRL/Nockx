using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.ClassExtensions.ApiResponses;

public static class VoiceChatUserGetResponseExtension {
	public static async Task<User?> ToUser(this VoiceChatUserGetResponse response, ulong voiceChatId, long userId, NockxKey privateKey, IEntityProvider<User> userProvider, IEntityProvider<VoiceChat> voiceChatProvider, CancellationToken cancellationToken = default) {
		if (response.JoinSignature is null)
			return new User {
				Id = -1,
				DisplayName = string.Empty,
				PublicKey = null!
			};
		
		User? user = await userProvider.GetByIdAsync(userId, privateKey, cancellationToken: cancellationToken);
		if (user is null)
			return null;

		VoiceChat? voiceChat = await voiceChatProvider.GetByUnsignedIdAsync(voiceChatId, privateKey, cachePermanently: true, cancellationToken: cancellationToken);
		if (voiceChat is null)
			return null;

		return voiceChat.VerifyJoin(response.JoinSignature, user.PublicKey) ? user : null;
	}
}