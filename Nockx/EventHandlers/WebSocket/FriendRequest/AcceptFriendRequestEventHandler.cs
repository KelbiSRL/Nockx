using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.WebSockets.FriendRequest;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;
using Nockx.Services.WebSocketService;

namespace Nockx.EventHandlers.WebSocket.FriendRequest;

public sealed class AcceptFriendRequestEventHandler(Func<Action<Model.FriendRequest>?> getListeners, IWebSocketService webSocketService, FriendRequestRequest friendRequestRequest) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.FriendRequest>? listeners = getListeners();
		if (listeners is null)
			return;
		
		FriendRequestAcceptWebSocketObject payload = ParseJson<FriendRequestAcceptWebSocketObject>(jsonElement);
		
		webSocketService.UpdateEntityVersion(EntityType.FriendRequest, payload.EntityVersion);

		ApiResponse<Model.FriendRequest> response = await friendRequestRequest.GetById(payload.Id, privateKey, cancellationToken);
		if (!response.Success)
			throw new InvalidOperationException($"Could not find friend request with ID {payload.Id}");

		if (!response.Response!.Accepted)
			return;
		
		listeners(response.Response);
	}, cancellationToken);
}