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

public sealed class CreateVoiceChatEventHandler(Func<Action<Model.VoiceChat>?> getListeners, IWebSocketService webSocketService, VoiceChatRequest voiceChatRequest) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.VoiceChat>? listeners = getListeners();
		if (listeners is null)
			return;

		VoiceChatCreateWebSocketObject payload = ParseJson<VoiceChatCreateWebSocketObject>(jsonElement);
		
		webSocketService.UpdateEntityVersion(EntityType.VoiceChat, payload.EntityVersion);

		ApiResponse<Model.VoiceChat> response = await voiceChatRequest.Get(payload.Id, privateKey, cancellationToken);
		if (!response.Success)
			throw new InvalidOperationException($"Could not find voice chat with ID {payload.Id}");
		
		listeners(response.Response!);
	}, cancellationToken);
}