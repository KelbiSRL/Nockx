using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.WebSockets.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;

namespace Nockx.EventHandlers.WebSocket.VoiceChat;

public sealed class JoinVoiceChatEventHandler(Func<Action<ulong, Model.User>?> getListeners, VoiceChatRequest voiceChatRequest) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<ulong, Model.User>? listeners = getListeners();
		if (listeners is null)
			return;
		
		VoiceChatJoinWebSocketObject payload = ParseJson<VoiceChatJoinWebSocketObject>(jsonElement);

		ApiResponse<Model.User> response = await voiceChatRequest.GetUser(payload.VoiceChatId, payload.UserId, privateKey, cancellationToken);
		if (!response.Success)
			throw new InvalidOperationException($"Could not find user with ID {payload.UserId} in voice chat with ID {payload.VoiceChatId}");
		
		listeners(payload.VoiceChatId, response.Response!);
	}, cancellationToken);
}