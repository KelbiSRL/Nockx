using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.WebSockets.VoiceChat;
using Nockx.Base.CryptographyTypes;

namespace Nockx.EventHandlers.WebSocket.VoiceChat;

public sealed class CloseVoiceChatEventHandler(Func<Action<ulong>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(() => {
		Action<ulong>? listeners = getListeners();
		if (listeners is null)
			return;
		
		VoiceChatCloseWebSocketObject payload = ParseJson<VoiceChatCloseWebSocketObject>(jsonElement);
		
		listeners(payload.Id);
	}, cancellationToken);
}