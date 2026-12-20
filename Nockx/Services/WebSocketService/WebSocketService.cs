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
		
		_eventHandlers[WebSocketEvent.SendFriendRequest] = new SendFriendRequestEventHandler(() => FriendRequestReceived, this, _friendRequestRequest);
		_eventHandlers[WebSocketEvent.AcceptFriendRequest] = new AcceptFriendRequestEventHandler(() => FriendRequestAccepted, this, _friendRequestRequest);
		_eventHandlers[WebSocketEvent.DeleteFriendRequest] = new DeleteFriendRequestEventHandler(() => FriendRequestDeleted, this);

		_eventHandlers[WebSocketEvent.ChangeDisplayName] = new UserChangeDisplayNameEventHandler(() => DisplayNameChanged, this, _userRequest);

		_eventHandlers[WebSocketEvent.CreateVoiceChat] = new CreateVoiceChatEventHandler(() => VoiceChatReceived, this, _voiceChatRequest);
		_eventHandlers[WebSocketEvent.ChangeConnectedUserVoiceChat] = new ChangeConnectedUserVoiceChatEventHandler(() => VoiceChatJoined, () => VoiceChatDisconnected, this, _voiceChatRequest);
		_eventHandlers[WebSocketEvent.CloseVoiceChat] = new CloseVoiceChatEventHandler(() => VoiceChatClosed, this);
		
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

			CancellationTokenSource catchupCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			try {
				await webSocket.ConnectAsync(new Uri($"wss://{Settings.GetInstance().Hostname}:3240/ws"), cancellationToken);
				// When it reconnects, reset recreationDelay to one second
				recreationDelay = TimeSpan.FromSeconds(1);
				
				long[] versions = GetEntityVersions();
				bool requestCatchup = true;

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

					byte[] messageBytes = ms.ToArray();
					if (messageBytes.Length is 1 && messageBytes[0] == '$') {
						if (requestCatchup) {
							requestCatchup = false;
							_ = Task.Run(async () => {
								try {
									await RetrieveMissedEventsAsync(versions, catchupCts.Token);
								} catch (OperationCanceledException) when (catchupCts.IsCancellationRequested) {
									
								} catch (Exception e) {
									// TODO: log
									webSocket.Abort(); // webSocket being disposed in the outer scope is not an issue, as the exception gets swallowed anyway and the outcome is the same
								}
							}, catchupCts.Token);
						}

						continue;
					}

					TypedWebSocketObject? parsedObject;
					try {
						parsedObject = JsonSerializer.Deserialize<TypedWebSocketObject>(messageBytes, Constants.IgnoreCase);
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

			await catchupCts.CancelAsync();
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
	
	public void UpdateEntityVersion(EntityType type, long version) => _lastEntityVersions[(int) type].UpdateVersion(version);
	
	private async Task RetrieveMissedEventsAsync(long[] entityVersions, CancellationToken cancellationToken = default) {
		for (int i = 0; i < entityVersions.Length && !cancellationToken.IsCancellationRequested; i++) {
			if (entityVersions[i] == -1)
				continue;

			using KeyStore.NockxKeyWrapper keyWrapper = _keyStore.Acquire();
			ApiResponse<TypedWebSocketObject[]> response = (EntityType) i switch {
				EntityType.Chat => await _chatRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.FriendRequest => await _friendRequestRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.Message => await _messageRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.User => await _userRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				EntityType.VoiceChat => await _voiceChatRequest.GetChanges(entityVersions[i], keyWrapper.PrivateKey, cancellationToken),
				_ => throw new ArgumentOutOfRangeException(nameof(entityVersions), "Passed array of versions is too large")
			};
			
			// TODO: update entity versions and make sure duplicates are not propagated to the listeners. highest version can be sent by the server and immediately registered by the client, but this does not prevent the same event being processed twice by both the realtime listener and this catchup (in case of version getting retrieved, event arriving realtime, being processed, then catchup being triggered and downloading the same event again)

			if (!response.Success) // TODO: handle this appropriately
				continue;

			foreach (TypedWebSocketObject obj in response.Response!)
				await _reconnectEventHandlers[obj.EventType].HandleAsync(obj.Data, keyWrapper.PrivateKey, cancellationToken);
		}
	}
}