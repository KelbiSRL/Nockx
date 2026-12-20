using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.WebSockets.User;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;
using Nockx.Services.WebSocketService;

namespace Nockx.EventHandlers.WebSocket.User;

public sealed class UserChangeDisplayNameEventHandler(Func<Action<Model.User>?> getListeners, IWebSocketService webSocketService, UserRequest userRequest) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.User>? listeners = getListeners();
		if (listeners is null)
			return;

		UserChangeDisplayNameWebSocketObject payload = ParseJson<UserChangeDisplayNameWebSocketObject>(jsonElement);
		
		webSocketService.UpdateEntityVersion(EntityType.User, payload.EntityVersion);

		ApiResponse<Model.User> response = await userRequest.Get(payload.Id, privateKey, cancellationToken);
		if (!response.Success)
			throw new InvalidOperationException($"Could not find user with ID {payload.Id}");

		listeners(response.Response!);
	}, cancellationToken);
}