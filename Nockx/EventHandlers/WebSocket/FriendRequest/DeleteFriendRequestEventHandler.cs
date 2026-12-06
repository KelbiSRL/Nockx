using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.WebSockets.FriendRequest;
using Nockx.Base.CryptographyTypes;

namespace Nockx.EventHandlers.WebSocket.FriendRequest;

public sealed class DeleteFriendRequestEventHandler(Func<Action<long>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(() => {
		Action<long>? listeners = getListeners();
		if (listeners is null)
			return;
		
		FriendRequestDeleteWebSocketObject payload = ParseJson<FriendRequestDeleteWebSocketObject>(jsonElement);

		listeners(payload.Id);
	}, cancellationToken);
}