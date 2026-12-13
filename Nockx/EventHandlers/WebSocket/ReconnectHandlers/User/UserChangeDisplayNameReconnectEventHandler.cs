using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.User;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.User;

public sealed class UserChangeDisplayNameReconnectEventHandler(Func<Action<Model.User>?> getListeners) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.User>? listeners = getListeners();
		if (listeners is null)
			return;

		Model.User? user = ParseJson<UserGetResponse>(jsonElement).ToUser();

		if (user is not null)
			listeners(user);
	}, cancellationToken);
}