using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.Message;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.Message;

public sealed class SendMessageReconnectEventHandler(Func<Action<Model.Message>?> getListeners, IEntityProvider<Chat> chatProvider, IEntityProvider<Model.User> userProvider) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.Message>? listeners = getListeners();
		if (listeners is null)
			return;

		Model.Message? message = await ParseJson<MessageGetResponse>(jsonElement).ToMessage(privateKey, chatProvider, userProvider, cancellationToken);

		if (message is not null)
			listeners(message);
	}, cancellationToken);
}