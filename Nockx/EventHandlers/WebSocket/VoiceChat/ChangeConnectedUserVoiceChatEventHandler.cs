using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.WebSockets.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;
using Nockx.Services.WebSocketService;

namespace Nockx.EventHandlers.WebSocket.VoiceChat;

public sealed class ChangeConnectedUserVoiceChatEventHandler(Func<Action<ulong, Model.User>?> getJoinListeners, Func<Action<ulong, long>?> getDisconnectListeners, IWebSocketService webSocketService, VoiceChatRequest voiceChatRequest) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<ulong, Model.User>? joinListeners = getJoinListeners();
		Action<ulong, long>? disconnectListeners = getDisconnectListeners();
		if (joinListeners is null && disconnectListeners is null)
			return;
		
		VoiceChatConnectedUserChangeWebSocketObject payload = ParseJson<VoiceChatConnectedUserChangeWebSocketObject>(jsonElement);
		
		webSocketService.UpdateEntityVersion(EntityType.VoiceChat, payload.EntityVersion);

		ApiResponse<Model.User> response = await voiceChatRequest.GetUser(payload.VoiceChatId, payload.UserId, privateKey, cancellationToken);
		if (!response.Success)
			throw new InvalidOperationException($"Could not find user with ID {payload.UserId} in voice chat with ID {payload.VoiceChatId}");

		if (joinListeners is not null && response.Response!.Id != -1)
			joinListeners(payload.VoiceChatId, response.Response!);
		else if (disconnectListeners is not null && response.Response!.Id == -1)
			disconnectListeners(payload.VoiceChatId, payload.UserId);
	}, cancellationToken);
}