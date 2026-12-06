using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;
using Nockx.Util;

namespace Nockx.EventHandlers.WebSocket;

public abstract class WebSocketEventHandler {
	public abstract Task HandleAsync(JsonElement jsonElement, NockxKey privateKey, CancellationToken cancellationToken = default);

	protected static T ParseJson<T>(JsonElement jsonElement) {
		T? payload;
		try {
			payload = jsonElement.Deserialize<T>(Constants.IgnoreCase);
		} catch (JsonException) {
			throw new InvalidOperationException($"Given object is not of type {nameof(T)}");
		}
		
		return payload ?? throw new InvalidOperationException($"Given object is not of type {nameof(T)}");
	}
}