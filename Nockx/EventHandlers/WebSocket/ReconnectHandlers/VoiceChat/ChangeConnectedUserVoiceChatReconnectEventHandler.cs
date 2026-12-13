using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.ApiModels.WebSockets.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.VoiceChat;

public sealed class ChangeConnectedUserVoiceChatReconnectEventHandler(Func<Action<ulong, Model.User>?> getJoinListeners, Func<Action<ulong, long>?> getDisconnectListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<ulong, Model.User>? joinListeners = getJoinListeners();
		Action<ulong, long>? disconnectListeners = getDisconnectListeners();
		if (joinListeners is null && disconnectListeners is null)
			return;
		
		VoiceChatGetResponse payload = ParseJson<VoiceChatGetResponse>(jsonElement); // TODO: it seems a whole state has to be passed. not just the user, because that information is unavailable. This would lead to different listeners though and make the whole system less efficient. A different solution has to be found
		
		if (joinListeners is not null && payload.Response!.Id != -1)
			joinListeners(payload..VoiceChatId, response.Response!);
		else if (disconnectListeners is not null && response.Response!.Id == -1)
			disconnectListeners(payload.VoiceChatId, payload.UserId);
	}, cancellationToken);
}