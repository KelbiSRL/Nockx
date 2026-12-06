using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.WebSockets.VoiceChat;
using Nockx.Base.CryptographyTypes;

namespace Nockx.EventHandlers.WebSocket.VoiceChat;

public sealed class DisconnectVoiceChatEventHandler(Func<Action<ulong, long>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(() => {
		Action<ulong, long>? listeners = getListeners();
		if (listeners is null)
			return;
		
		VoiceChatDisconnectWebSocketObject payload = ParseJson<VoiceChatDisconnectWebSocketObject>(jsonElement);
		
		listeners(payload.VoiceChatId, payload.UserId);
	}, cancellationToken);
}