using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.WebSockets.Message;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.WebSocketService;

namespace Nockx.EventHandlers.WebSocket.Message;

public sealed class DeleteMessageEventHandler(Func<Action<long, long>?> getListeners, IWebSocketService webSocketService) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(() => {
		Action<long, long>? listeners = getListeners();
		if (listeners is null)
			return;
		
		MessageDeleteWebSocketObject payload = ParseJson<MessageDeleteWebSocketObject>(jsonElement);
		
		webSocketService.UpdateEntityVersion(EntityType.Message, payload.EntityVersion);

		listeners(payload.ChatId, payload.MessageId);
	}, cancellationToken);
}