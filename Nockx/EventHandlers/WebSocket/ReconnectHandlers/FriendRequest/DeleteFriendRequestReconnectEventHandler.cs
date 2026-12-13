using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.FriendRequest;
using Nockx.Base.CryptographyTypes;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.FriendRequest;

public sealed class DeleteFriendRequestReconnectEventHandler(Func<Action<long>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(() => {
		Action<long>? listeners = getListeners();
		if (listeners is null)
			return;
		
		FriendRequestGetResponse payload = ParseJson<FriendRequestGetResponse>(jsonElement);

		listeners(payload.Id);
	}, cancellationToken);
}