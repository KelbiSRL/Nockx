using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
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
using Nockx.EventHandlers.WebSocket.ReconnectHandlers.FriendRequest;
using Nockx.EventHandlers.WebSocket.ReconnectHandlers.Message;
using Nockx.EventHandlers.WebSocket.ReconnectHandlers.User;
using Nockx.EventHandlers.WebSocket.ReconnectHandlers.VoiceChat;
using Nockx.EventHandlers.WebSocket.User;
using Nockx.EventHandlers.WebSocket.VoiceChat;
using Nockx.Model;
using Nockx.Services.ApiService;
using Nockx.Services.Providers;
using Nockx.Util;

namespace Nockx.Services.WebSocketService;

public enum EntityType {
	Chat,
	FriendRequest,
	Message,
	User,
	VoiceChat
}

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

	private readonly ChatRequest _chatRequest;
	private readonly FriendRequestRequest _friendRequestRequest;
	private readonly MessageRequest _messageRequest;
	private readonly UserRequest _userRequest;
	private readonly VoiceChatRequest _voiceChatRequest;
	
	private readonly KeyStore _keyStore;
	private readonly Dictionary<string, WebSocketEventHandler> _eventHandlers = [];
	private readonly Dictionary<string, WebSocketEventHandler> _reconnectEventHandlers = [];
	private readonly Channel<TypedWebSocketObject> _queuedEvents = Channel.CreateUnbounded<TypedWebSocketObject>();

	private readonly ThreadSafeEntityVersion[] _lastEntityVersions = [.. Enumerable.Range(0, Enum.GetValues<EntityType>().Length).Select(_ => new ThreadSafeEntityVersion())];

	public WebSocketService(
		KeyStore keyStore,
		ChatRequest chatRequest,
		FriendRequestRequest friendRequestRequest,
		MessageRequest messageRequest,
		UserRequest userRequest,
		VoiceChatRequest voiceChatRequest,
		IEntityProvider<Chat> chatProvider,
		IEntityProvider<User> userProvider,
		IEntityProvider<VoiceChat> voiceChatProvider) {
		_keyStore = keyStore;

		_chatRequest = chatRequest;
		_friendRequestRequest = friendRequestRequest;
		_messageRequest = messageRequest;
		_userRequest = userRequest;
		_voiceChatRequest = voiceChatRequest;
		
		_eventHandlers[WebSocketEvent.SendMessage] = new SendMessageEventHandler(() => MessageReceived, this, _messageRequest);
		_eventHandlers[WebSocketEvent.DeleteMessage] = new DeleteMessageEventHandler(() => MessageDeleted, this);
		
		_eventHandlers[WebSocketEvent.SendFriendRequest] = new SendFriendRequestEventHandler(() => FriendRequestReceived, _friendRequestRequest);
		_eventHandlers[WebSocketEvent.AcceptFriendRequest] = new AcceptFriendRequestEventHandler(() => FriendRequestAccepted, _friendRequestRequest);
		_eventHandlers[WebSocketEvent.DeleteFriendRequest] = new DeleteFriendRequestEventHandler(() => FriendRequestDeleted);

		_eventHandlers[WebSocketEvent.ChangeDisplayName] = new UserChangeDisplayNameEventHandler(() => DisplayNameChanged, _userRequest);

		_eventHandlers[WebSocketEvent.CreateVoiceChat] = new CreateVoiceChatEventHandler(() => VoiceChatReceived, _voiceChatRequest);
		_eventHandlers[WebSocketEvent.ChangeConnectedUserVoiceChat] = new ChangeConnectedUserVoiceChatEventHandler(() => VoiceChatJoined, () => VoiceChatDisconnected, _voiceChatRequest);
		_eventHandlers[WebSocketEvent.CloseVoiceChat] = new CloseVoiceChatEventHandler(() => VoiceChatClosed);
		
		_reconnectEventHandlers[WebSocketEvent.SendMessage] = new SendMessageReconnectEventHandler(() => MessageReceived, chatProvider, userProvider);
		_reconnectEventHandlers[WebSocketEvent.DeleteMessage] = new DeleteMessageReconnectEventHandler(() => MessageDeleted);
		
		_reconnectEventHandlers[WebSocketEvent.SendFriendRequest] = new SendFriendRequestReconnectEventHandler(() => FriendRequestReceived, userProvider);
		_reconnectEventHandlers[WebSocketEvent.AcceptFriendRequest] = new AcceptFriendRequestReconnectEventHandler(() => FriendRequestAccepted, userProvider);
		_reconnectEventHandlers[WebSocketEvent.DeleteFriendRequest] = new DeleteFriendRequestReconnectEventHandler(() => FriendRequestDeleted);

		_reconnectEventHandlers[WebSocketEvent.ChangeDisplayName] = new UserChangeDisplayNameReconnectEventHandler(() => DisplayNameChanged);

		_reconnectEventHandlers[WebSocketEvent.CreateVoiceChat] = new CreateVoiceChatReconnectEventHandler(() => VoiceChatReceived, userProvider);
		_reconnectEventHandlers[WebSocketEvent.ChangeConnectedUserVoiceChat] = new ChangeConnectedUserVoiceChatReconnectEventHandler(() => VoiceChatJoined, () => VoiceChatDisconnected, userProvider, voiceChatProvider);
		_reconnectEventHandlers[WebSocketEvent.CloseVoiceChat] = new CloseVoiceChatReconnectEventHandler(() => VoiceChatClosed);
	}
	
	protected override async Task ExecuteAsync(CancellationToken cancellationToken) {
		TimeSpan recreationDelay = TimeSpan.FromSeconds(1);
		
		_ = ProcessEventsAsync(cancellationToken);
		
		while (!cancellationToken.IsCancellationRequested) {
			using ClientWebSocket webSocket = new ();
			webSocket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
			webSocket.Options.KeepAliveTimeout = TimeSpan.FromSeconds(15);

			try {
				// TODO: get last version here (or at least before events get handled, so that should be anywhere before receiveasync)
				
				await webSocket.ConnectAsync(new Uri($"wss://{Settings.GetInstance().Hostname}:3240/ws"), cancellationToken);
				// When it reconnects, reset recreationDelay to one second
				recreationDelay = TimeSpan.FromSeconds(1);
				
				// TODO: move this according to the other two todos
				RetrieveMissedEvents();

				byte[] buffer = new byte[1024];
				while (webSocket.State == WebSocketState.Open) {
					using MemoryStream ms = new ();

					WebSocketReceiveResult result;
					do {
						// TODO: retrieve missed events with the version gotten before. the retrieval should happen after receiveasync is called. otherwise events could be missed.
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

	public long[] GetEntityVersions() => [.. _lastEntityVersions.Select(version => version.GetLastVersion())];
	
	public async Task RetrieveMissedEventsAsync(long[] entityVersions, CancellationToken cancellationToken = default) {
		for (int i = 0; i < entityVersions.Length; i++) {
			if (entityVersions[i] == -1)
				continue;

			using KeyStore.NockxKeyWrapper keyWrapper = _keyStore.Acquire();
			ApiResponse<TypedWebSocketObject[]> response = (EntityType) i switch {
				EntityType.Chat => await _chatRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken), // TODO: trigger an update for all these chats somehow (also the other entities)
				EntityType.FriendRequest => await _friendRequestRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.Message => await _messageRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.User => await _userRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.VoiceChat => await _voiceChatRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				_ => throw new ArgumentOutOfRangeException(nameof(entityVersions), "Passed array of versions is too large")
			};

			if (!response.Success) // TODO: handle this appropriately
				continue;

			foreach (TypedWebSocketObject obj in response.Response!)
				await _reconnectEventHandlers[obj.EventType].HandleAsync(obj.Data, keyWrapper.PrivateKey, cancellationToken);
		}
	}
}