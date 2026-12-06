using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Nockx.ApiEndpoints;
using Nockx.ApiModels.WebSockets;
using Nockx.EventHandlers.WebSocket;
using Nockx.EventHandlers.WebSocket.FriendRequest;
using Nockx.EventHandlers.WebSocket.Message;
using Nockx.EventHandlers.WebSocket.User;
using Nockx.EventHandlers.WebSocket.VoiceChat;
using Nockx.Model;
using Nockx.Util;

namespace Nockx.Services.WebSocketService;

public class WebSocketService : BackgroundService, IWebSocketService {
	public event Action<Message>? MessageReceived;
	public event Action<long, long>? MessageDeleted;
	
	public event Action<FriendRequest>? FriendRequestReceived;
	public event Action<FriendRequest>? FriendRequestAccepted;
	public event Action<long>? FriendRequestDeleted;

	public event Action<User>? DisplayNameChanged;

	public event Action<VoiceChat>? VoiceChatReceived;
	public event Action<ulong, User>? VoiceChatJoined;
	public event Action<ulong, long>? VoiceChatDisconnected;
	public event Action<ulong>? VoiceChatClosed;
	
	private readonly KeyStore _keyStore;
	private readonly Dictionary<string, WebSocketEventHandler> _eventHandlers = [];
	private readonly Channel<TypedWebSocketObject> _queuedEvents = Channel.CreateUnbounded<TypedWebSocketObject>();

	private long _lastMessageVersion = -1;

	public WebSocketService(KeyStore keyStore, MessageRequest messageRequest, FriendRequestRequest friendRequestRequest, UserRequest userRequest, VoiceChatRequest voiceChatRequest) {
		_keyStore = keyStore;
		_eventHandlers[WebSocketEvent.SendMessage] = new SendMessageEventHandler(() => MessageReceived, this, messageRequest);
		_eventHandlers[WebSocketEvent.DeleteMessage] = new DeleteMessageEventHandler(() => MessageDeleted, this);
		
		_eventHandlers[WebSocketEvent.SendFriendRequest] = new SendFriendRequestEventHandler(() => FriendRequestReceived, friendRequestRequest);
		_eventHandlers[WebSocketEvent.AcceptFriendRequest] = new AcceptFriendRequestEventHandler(() => FriendRequestAccepted, friendRequestRequest);
		_eventHandlers[WebSocketEvent.DeleteFriendRequest] = new DeleteFriendRequestEventHandler(() => FriendRequestDeleted);

		_eventHandlers[WebSocketEvent.ChangeDisplayName] = new UserChangeDisplayNameEventHandler(() => DisplayNameChanged, userRequest);

		_eventHandlers[WebSocketEvent.CreateVoiceChat] = new CreateVoiceChatEventHandler(() => VoiceChatReceived, voiceChatRequest);
		_eventHandlers[WebSocketEvent.JoinVoiceChat] = new JoinVoiceChatEventHandler(() => VoiceChatJoined, voiceChatRequest);
		_eventHandlers[WebSocketEvent.DisconnectVoiceChat] = new DisconnectVoiceChatEventHandler(() => VoiceChatDisconnected);
		_eventHandlers[WebSocketEvent.CloseVoiceChat] = new CloseVoiceChatEventHandler(() => VoiceChatClosed);
	}

	public long GetLastMessageVersion() => Volatile.Read(ref _lastMessageVersion);
	
	public void UpdateMessageVersion(long messageVersion) {
		long currentVersion;
		do {
			currentVersion = Volatile.Read(ref _lastMessageVersion);
			if (messageVersion <= currentVersion)
				return;
		} while (Interlocked.CompareExchange(ref _lastMessageVersion, messageVersion, currentVersion) != currentVersion);
	}
	
	protected override async Task ExecuteAsync(CancellationToken cancellationToken) {
		TimeSpan recreationDelay = TimeSpan.FromSeconds(1);
		
		_ = ProcessEventsAsync(cancellationToken);
		
		while (!cancellationToken.IsCancellationRequested) {
			if (GetLastMessageVersion() != -1) {
				// TODO: get all changes and process them (also do this for everything else somehow)
			}
			
			using ClientWebSocket webSocket = new ();
			webSocket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
			webSocket.Options.KeepAliveTimeout = TimeSpan.FromSeconds(15);

			try {
				await webSocket.ConnectAsync(new Uri($"wss://{Settings.GetInstance().Hostname}:3240/ws"), cancellationToken);
				// When it reconnects, reset recreationDelay to one second
				recreationDelay = TimeSpan.FromSeconds(1);

				byte[] buffer = new byte[1024];
				while (webSocket.State == WebSocketState.Open) {
					using MemoryStream ms = new ();

					WebSocketReceiveResult result;
					do {
						result = await webSocket.ReceiveAsync(buffer, cancellationToken);

						if (result is { MessageType: WebSocketMessageType.Close })
							throw new WebSocketException();

						ms.Write(buffer, 0, result.Count);
					} while (!result.EndOfMessage);

					TypedWebSocketObject? parsedObject;
					try {
						parsedObject = JsonSerializer.Deserialize<TypedWebSocketObject>(ms.ToArray(), Constants.IgnoreCase);
					} catch (JsonException) {
						// TODO: log
						parsedObject = null;
					}

					if (parsedObject is null)
						continue;

					await _queuedEvents.Writer.WriteAsync(parsedObject, cancellationToken);
				}
			} catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
				break;
			} catch (Exception e) {
				Console.WriteLine(e.ToString()); // TODO: log properly
			}

			webSocket.Abort();
			try {
				await Task.Delay(recreationDelay, cancellationToken);
			} catch (OperationCanceledException) {
				break;
			}

			// Increase recreationDelay for the case that it keeps failing to reconnect
			recreationDelay = TimeSpan.FromSeconds(Math.Min(recreationDelay.TotalSeconds * 2, 30));
		}
	}

	private Task ProcessEventsAsync(CancellationToken cancellationToken) => Task.Run(async () => {
		await foreach (TypedWebSocketObject typedWebSocketObject in _queuedEvents.Reader.ReadAllAsync(cancellationToken)) try {
			using KeyStore.NockxKeyWrapper keyWrapper = _keyStore.Acquire();
			await _eventHandlers[typedWebSocketObject.EventType].HandleAsync(typedWebSocketObject.Data, keyWrapper.PrivateKey, cancellationToken);
		} catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
			break;
		} catch (Exception e) {
			// TODO: log
		}
	}, cancellationToken);
}