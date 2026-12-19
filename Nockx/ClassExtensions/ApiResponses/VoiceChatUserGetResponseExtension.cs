using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.ClassExtensions.ApiResponses;

public static class VoiceChatUserGetResponseExtension {
	public static async Task<User?> ToUserAsync(this VoiceChatUserGetResponse response, NockxKey privateKey, IEntityProvider<User> userProvider, IEntityProvider<VoiceChat> voiceChatProvider, CancellationToken cancellationToken = default) {
		if (response.JoinSignature is null)
			return new User {
				Id = -1,
				DisplayName = string.Empty,
				PublicKey = null!
			};
		
		User? user = await userProvider.GetByIdAsync(response.UserId, privateKey, cancellationToken: cancellationToken);
		if (user is null)
			return null;

		VoiceChat? voiceChat = await voiceChatProvider.GetByUnsignedIdAsync(response.VoiceChatId, privateKey, cachePermanently: true, cancellationToken: cancellationToken);
		if (voiceChat is null)
			return null;

		return voiceChat.VerifyJoin(response.JoinSignature.ToCombinedSignature(), user.PublicKey) ? user : null;
	}
}