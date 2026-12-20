using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.WebSockets.Message;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;
using Nockx.Services.WebSocketService;

namespace Nockx.EventHandlers.WebSocket.Message;

public sealed class SendMessageEventHandler(Func<Action<Model.Message>?> getListeners, IWebSocketService webSocketService, MessageRequest messageRequest) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.Message>? listeners = getListeners();
		if (listeners is null)
			return;

		MessageSendWebSocketObject payload = ParseJson<MessageSendWebSocketObject>(jsonElement);
		
		webSocketService.UpdateEntityVersion(EntityType.Message, payload.EntityVersion);

		ApiResponse<Model.Message> response = await messageRequest.Get(payload.Id, privateKey, cancellationToken);
		if (!response.Success)
			throw new InvalidOperationException($"Could not find message with ID {payload.Id}");

		listeners(response.Response!);
	}, cancellationToken);
}