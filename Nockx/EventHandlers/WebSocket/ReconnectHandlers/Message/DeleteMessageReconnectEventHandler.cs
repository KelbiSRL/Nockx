using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.Message;
using Nockx.Base.CryptographyTypes;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.Message;

public sealed class DeleteMessageReconnectEventHandler(Func<Action<long, long>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<long, long>? listeners = getListeners();
		if (listeners is null)
			return;

		MessageGetResponse payload = ParseJson<MessageGetResponse>(jsonElement);

		listeners(payload.ChatId, payload.Id);
	}, cancellationToken);
}