using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Services.Providers;

namespace Nockx.EventHandlers.WebSocket.ReconnectHandlers.VoiceChat;

public sealed class CreateVoiceChatReconnectEventHandler(Func<Action<Model.VoiceChat>?> getListeners, IEntityProvider<Model.User> userProvider) : WebSocketEventHandler {
	public override Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default) => Task.Run(async () => {
		Action<Model.VoiceChat>? listeners = getListeners();
		if (listeners is null)
			return;

		Model.VoiceChat? voiceChat = await ParseJson<VoiceChatGetResponse>(jsonElement).ToVoiceChat(privateKey, userProvider, cancellationToken);
		
		if (voiceChat is not null)
			listeners(voiceChat);
	}, cancellationToken);
}