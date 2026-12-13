using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.Base.CryptographyTypes;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.VoiceChat;

public sealed class CloseVoiceChatReconnectEventHandler(Func<Action<ulong>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(() => {
		Action<ulong>? listeners = getListeners();
		if (listeners is null)
			return;
		
		VoiceChatGetResponse payload = ParseJson<VoiceChatGetResponse>(jsonElement);
		
		listeners(payload.Id);
	}, cancellationToken);
}