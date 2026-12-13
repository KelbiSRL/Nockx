using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.FriendRequest;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Services.Providers;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.FriendRequest;

public sealed class SendFriendRequestReconnectEventHandler(Func<Action<Model.FriendRequest>?> getListeners, IEntityProvider<Model.User> userProvider) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.FriendRequest>? listeners = getListeners();
		if (listeners is null)
			return;

		Model.FriendRequest? friendRequest = await ParseJson<FriendRequestGetResponse>(jsonElement).ToFriendRequest(privateKey, userProvider, cancellationToken: cancellationToken);
	
		if (friendRequest is not null)
			listeners(friendRequest);
	}, cancellationToken);
}