using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Services.Providers;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.VoiceChat;

public sealed class ChangeConnectedUserVoiceChatReconnectEventHandler(Func<Action<ulong, Model.User>?> getJoinListeners, Func<Action<ulong, long>?> getDisconnectListeners, IEntityProvider<Model.User> userProvider, IEntityProvider<Model.VoiceChat> voiceChatProvider) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<ulong, Model.User>? joinListeners = getJoinListeners();
		Action<ulong, long>? disconnectListeners = getDisconnectListeners();
		if (joinListeners is null && disconnectListeners is null)
			return;
		
		VoiceChatUserGetResponse response = ParseJson<VoiceChatUserGetResponse>(jsonElement);

		if (joinListeners is not null && response.Exists) {
			Model.User? user = await response.ToUserAsync(privateKey, userProvider, voiceChatProvider, cancellationToken);
			if (user is not null)
				joinListeners(response.VoiceChatId, user);
		} else if (disconnectListeners is not null && !response.Exists) {
			disconnectListeners(response.VoiceChatId, response.UserId);
		}
	}, cancellationToken);
}