using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Avalonia.Threading;
using Nockx.ApiModels.Request.FriendRequest;
using Nockx.ApiModels.Request.MakeChatRead;
using Nockx.ApiModels.Response.Chat;
using Nockx.ApiModels.Response.Message;
using Nockx.Base;
using Nockx.Base.ClassExtensions;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Pkcs;
using OsNotifications;
using SecureChat.ApiEndpoints;
using SecureChat.ApiModelExtensions.Response.Message;
using SecureChat.Audio;
using SecureChat.ClassExtensions;
using SecureChat.Util;
using SecureChat.Windows;
using Message = SecureChat.Model.Message;

namespace SecureChat;

public class MainWindowController {
	public CallPopupWindow? CallWindow;
	
	public readonly RsaKeyParameters PublicKey;
	private readonly RsaKeyParameters _privateKey;

	private readonly MainWindow _context;
	private readonly MainWindowModel _model;
	private ClientWebSocket _webSocket;

	private bool _isWebsocketInitialized;
	private bool _isWebsocketReinitializing;
	private bool _isWindowActivated;
	private Timer _keepAliveTimer;
	private long _lastMessageId;

	public MainWindowController(MainWindow context, MainWindowModel model) {
		_context = context;
		_model = model;

		using (StreamReader reader = File.OpenText(Constants.PublicKeyFile)) {
			PemReader pemReader = new (reader);
			PublicKey = (RsaKeyParameters) pemReader.ReadObject();
		}

		using (StreamReader reader = File.OpenText(Constants.PrivateKeyFile)) {
			PemReader pemReader = new (reader);
			_privateKey = (RsaKeyParameters) ((AsymmetricCipherKeyPair) pemReader.ReadObject()).Private;
		}
		
		// Check if new chats were created while offline
		CheckForNewChats().CatchExceptions();

		// TODO: convert this constructor to a static async method, so that this below doesn't lead to weird consequences
		Task.Run(async () => {
			MessageGetResponse? response = await MessageRequest.GetLastReceived(HttpUtility.UrlEncode(PublicKey.ToBase64String()), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
			_lastMessageId = response?.Id ?? -1;
		
			_webSocket = new ClientWebSocket();
			await InitializeWebsocket(true, false);
		}).CatchExceptions();
	}

	private async Task CheckForNewChats() {
		ChatGetResponse[] response = await ChatRequest.Get(HttpUtility.UrlEncode(PublicKey.ToBase64String()), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		
		foreach (ChatGetResponse responseElement in response) {
			if (responseElement.IsGroupChat) // TODO: get this implemented
				continue;

			string foreignKey = responseElement.Members.First(s => s != PublicKey.ToBase64String());
			// TODO: actually always get the name
			string foreignName = foreignKey;
			try {
				foreignName = await DisplayNameRequest.Get(foreignKey);
			} catch (Exception) {
				
			}

			_context.AddUser(responseElement.ChatId, RsaKeyParametersExtension.FromBase64String(foreignKey), foreignName, false);
		//	_model.SetChatReadStatus(responseElement.ChatId, responseElement.); TODO: implement retrieving chat read status
			_model.UpdateName(responseElement.ChatId, foreignName);
		}
	}

	private async Task InitializeWebsocket(bool isCalledFromUi, bool isReinitializing) {
		using CancellationTokenSource cts = new (5000);
		try {
			await _webSocket.ConnectAsync(new Uri($"wss://{Settings.GetInstance().Hostname}:3240/ws"), cts.Token);

			string keyBase64 = PublicKey.ToBase64String();
			long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			JsonObject message = new () {
				["key"] = keyBase64,
				["timestamp"] = timestamp,
				["signature"] = Cryptography.Sign(keyBase64 + timestamp, _privateKey)
			};
			await _webSocket.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message)), WebSocketMessageType.Text, true, CancellationToken.None);

			_keepAliveTimer = new Timer(_ => { // Send ping
				try {
					_webSocket.SendAsync((byte[]) [0x05], WebSocketMessageType.Binary, true, CancellationToken.None).GetAwaiter().GetResult();
				} catch (Exception) {
					// ignored
				}
			}, null, 0, 5000);
			
			_isWebsocketInitialized = true;

			// Retrieve lost messages in case of reinitialization due to connection loss
			if (isReinitializing) {
				MessageGetResponse[] response = await MessageRequest.GetAll(HttpUtility.UrlEncode(keyBase64), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), _lastMessageId);
				_lastMessageId = response[^1].Id;
				
				RsaKeyParameters? foreignKey = _context.GetCurrentChatIdentity();
				List<long> chatIds = response.DistinctBy(elem => elem.ChatId).Select(elem => elem.ChatId).ToList();
				
				// Flag chats as unread
				await Dispatcher.UIThread.InvokeAsync(() => {
					foreach (long chatId in chatIds)
						_model.SetChatReadStatus(chatId, false);
				});
				
				if (chatIds.Count > 0)
					Sounds.Notification.Play();
				
				// Update current chat
				if (foreignKey != null) {
					Model.Message[] messages = await _context.ChatPanel.RetrieveUnretrievedMessages();
					if (messages.Length > 0) {
						if (chatIds.Count == 0)
							Sounds.Notification.Play();
						
						if (!_isWindowActivated) {
							try {
								Notifications.ShowNotification(messages[^1].DisplayName, messages[^1].Body);
							} catch (PlatformNotSupportedException e) {
								Console.WriteLine(e);
							}
						}
					}
				}
			}
		} catch (OperationCanceledException) when (cts.IsCancellationRequested) {
			if (!isCalledFromUi)
				return;
			_context.ShowPopupWindowOnTop(new ErrorPopupWindow($"Websocket timeout ({Settings.GetInstance().Hostname})"));
		} catch (WebSocketException) {
			if (!isCalledFromUi)
				return;
			_context.ShowPopupWindowOnTop(new ErrorPopupWindow($"Websocket could not be connected ({Settings.GetInstance().Hostname})"));
		} catch (Exception e) {
			Console.WriteLine(e);
		}
	}

	private async Task ReinitializeWebsocket() {
		_isWebsocketReinitializing = true;
		if (_isWebsocketInitialized) {
			_isWebsocketInitialized = false;
			await _keepAliveTimer.DisposeAsync();
			_webSocket.Abort();
			_webSocket.Dispose();
		} else {
			_isWebsocketInitialized = false;
		}

		_webSocket = new ClientWebSocket();

		await InitializeWebsocket(false, true);

		_isWebsocketReinitializing = false;
	}

	public async Task ListenOnWebsocket() {
		try {
			while (!_isWebsocketInitialized)
				await Task.Delay(1000);

			const int arrSize = 1024;
			byte[] buffer = new byte[arrSize];

			Timer timer = new (_ => {
				if (_webSocket.State != WebSocketState.Open && !_isWebsocketReinitializing)
					ReinitializeWebsocket().GetAwaiter().GetResult();
			}, null, 0, 5000);

			CancellationTokenSource websocketAutoCloseTokenSource = new ();
			Task.Run(async () => {
				while (true) try {
					await Task.Delay(10000, websocketAutoCloseTokenSource.Token);
					if (_webSocket.State == WebSocketState.Open)
						await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "timeout", CancellationToken.None);
				} catch (Exception) {
					websocketAutoCloseTokenSource.Dispose();
					websocketAutoCloseTokenSource = new CancellationTokenSource();
				}
			});
			
			while (true) {
				bool doContinue = false;
				List<byte> bytes = [];
				WebSocketReceiveResult result;
				try {
					if (!_isWebsocketInitialized)
						throw new WebSocketException();

					do {
						result = await _webSocket.ReceiveAsync(buffer, CancellationToken.None);

						if (result is { MessageType: WebSocketMessageType.Binary, Count: 1 } && buffer[0] == 0x06) {
							await websocketAutoCloseTokenSource.CancelAsync();
							doContinue = true;
							break;
						}
						bytes.AddRange(buffer[..result.Count]);
					} while (result.Count == arrSize);
				} catch (Exception e) {
					Console.WriteLine(e.ToString());
					await Task.Delay(500);
					continue;
				}
				
				if (doContinue)
					continue;

				/*
				 * TODO: make sure that no feedback is given on whether ciphertext is correct or not. Let it fail silently if incorrect.
				 * Also make sure that any time plaintext is received, there is a signature which matches the plaintext, NOT JUST THE TIMESTAMP.
				 * Possibly check this in other sections of the code too
				 */
				Dictionary<string, Action<JsonObject>> actions = new () {
					["add"] = message => {
						MessageGetResponse? content = JsonSerializer.Deserialize<MessageGetResponse>(message["data"]!.GetValue<string>(), Constants.IgnoreCase);
						
						Message? decryptedMessage = content?.DecryptToMessage();
						if (decryptedMessage is null)
							return;
						
						_lastMessageId = decryptedMessage.Id;
						bool isMessageFocused = AddMessageFromWebsocket(decryptedMessage);

						if (isMessageFocused && _isWindowActivated) {
							MakeChatReadRequest.Post(new MakeChatReadPostRequest {
								ChatId = decryptedMessage.ChatId,
								Key = PublicKey.ToBase64String(),
								Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
							});
						} else {
							Sounds.Notification.Play();
							try {
								Notifications.ShowNotification(decryptedMessage.DisplayName, decryptedMessage.Body);
							} catch (PlatformNotSupportedException e) {
								Console.WriteLine(e);
							}
						}
					},
					["delete"] = DeleteMessage,
					["callAccepted"] = message => { // TODO: test this
						string senderKeyBase64 = message["sender"]!.GetValue<string>();
						long timestamp = message["timestamp"]!.GetValue<long>();
						string signature = message["signature"]!.GetValue<string>();
						
						if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - timestamp > 10000) // Unable to verify authenticity, because of possible replay attack
							return;
						
						// TODO: sign the unencrypted key in the signature instead
						if (!Cryptography.Verify(senderKeyBase64 + timestamp, signature, null, RsaKeyParametersExtension.FromBase64String(senderKeyBase64), false))
							return;
						
						if (_context.CallPopupWindow != null && _context.CallPopupWindow.ForeignKey.ToBase64String() == senderKeyBase64)
							_context.CallPopupWindow.OnOtherPersonJoined();
					},
					["callStart"] = message => {
						Sounds.Ringtone.Repeat();

						string senderKeyBase64 = message["sender"]!["key"]!.GetValue<string>();
						string displayName = message["sender"]!["displayName"]!.GetValue<string>();
						long timestamp = message["timestamp"]!.GetValue<long>();
						string signature = message["signature"]!.GetValue<string>();

						if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - timestamp > 10000) // Unable to verify authenticity, because of possible replay attack
							return;
						
						// TODO: check whether caller is a friend and sign the unencrypted key in the signature instead
						if (!Cryptography.Verify(senderKeyBase64 + timestamp, signature, null, RsaKeyParametersExtension.FromBase64String(senderKeyBase64), false))
							return;
						
						ShowCallPrompt(RsaKeyParametersExtension.FromBase64String(senderKeyBase64), displayName, timestamp);
					},
					["callClose"] = message => {
						if (CallWindow == null)
							return;
						
						if (message["sender"]!.GetValue<string>() == CallWindow.ForeignKey.ToBase64String())
							CallWindow.Close();
					},
					["privateKeyRequest"] = message => {
						string senderKeyBase64 = message["sender"]!.GetValue<string>();
						RsaKeyParameters foreignPublicKey = RsaKeyParametersExtension.FromBase64String(senderKeyBase64);
						long timestamp = message["timestamp"]!.GetValue<long>();
						string signature = message["signature"]!.GetValue<string>();

						if (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - timestamp > 10000) // Unable to verify authenticity, because of possible replay attack
							return;

						if (!Cryptography.Verify(timestamp.ToString(), signature, null, foreignPublicKey, false))
							return;

						byte[] privateKeyBytes = PrivateKeyInfoFactory.CreatePrivateKeyInfo(_privateKey).GetEncoded();
						byte[] aesKey = Cryptography.GenerateAesKey();
						byte[] cipherBytes = Cryptography.EncryptWithAes(privateKeyBytes, privateKeyBytes.Length, aesKey);
						byte[] encryptedKey = Cryptography.EncryptAesKey(aesKey, foreignPublicKey);

						byte[] qrData = new byte[Cryptography.AesKeyLength + cipherBytes.Length];
						Buffer.BlockCopy(encryptedKey, 0, qrData, 0, Cryptography.AesKeyLength);
						Buffer.BlockCopy(cipherBytes, 0, qrData, Cryptography.AesKeyLength, cipherBytes.Length);

						_context.UserInfoPanel.ShowQrCodeConfirmationWindow(senderKeyBase64, qrData);
					},
					["addFriendRequest"] = friendRequest => {
						FriendRequest request = new () {
							Accepted = false,
							SenderKey = friendRequest["sender"]!["key"]!.GetValue<string>(),
							SenderName = friendRequest["sender"]!["displayName"]!.GetValue<string>(),
							ReceiverKey = PublicKey.ToBase64String()
						};
						
						_context.AddFriendRequest(request);
						
						Sounds.Notification.Play();
						if (!_isWindowActivated) {
							try {
								Notifications.ShowNotification("Friend request", $"{request.SenderName} has sent you a friend request");
							} catch (PlatformNotSupportedException e) {
								Console.WriteLine(e);
							}
						}
					},
					["acceptFriendRequest"] = friendRequest => {
						// TODO: handle this
					},
					["removeFriendRequest"] = friendRequest => { // TODO: possibly add verification here, so that person B can't remove person A's friend request. The problem is that the server can spoof this anyway at all times even with verifications
						_context.RemoveFriendRequest(friendRequest["sender"]!.GetValue<string>());
					}
				};

				JsonObject messageJson = JsonNode.Parse(Encoding.UTF8.GetString(bytes.ToArray()))!.AsObject(); // TODO: possibly send it as {"action": "someAction", "data": "{\"field1\": \"value1\"}"}, so that data can be parsed with JsonSerializer.Deserialize<SomeObject> instead of parsing, formatting and then parsing again
				try {
					actions[messageJson["action"]!.GetValue<string>()](messageJson);
				} catch (Exception e) {
					Console.WriteLine(e);
				}
			}
		} catch (Exception e) {
			Console.WriteLine(e);
		}
	}

	// There is nothing enforcing that the message came from the websocket, but it just makes it clearer where to use this method
	private bool AddMessageFromWebsocket(Message message) {
		_context.AddUser(message.ChatId, RsaKeyParametersExtension.FromBase64String(message.Sender), message.DisplayName, false);
		_model.UpdateName(message.ChatId, message.DisplayName);

		RsaKeyParameters? currentChatForeignPublicKey = _context.GetCurrentChatIdentity();
		if (currentChatForeignPublicKey is null || currentChatForeignPublicKey.ToBase64String() != message.Sender) {
			_model.SetChatReadStatus(message.ChatId, false);
			return false;
		}

		_context.ChatPanel.AddMessage(message);
		return true;
	}

	private void DeleteMessage(JsonObject messageJson) {
		RsaKeyParameters sender = RsaKeyParametersExtension.FromBase64String(messageJson["sender"]!["key"]!.GetValue<string>());
		
		RsaKeyParameters? currentChatForeignPublicKey = _context.GetCurrentChatIdentity();
		if (currentChatForeignPublicKey == null || !currentChatForeignPublicKey.Equals(sender))
			return;

		_context.ChatPanel.RemoveMessage(messageJson["id"]!.GetValue<long>());
	}

	private void ShowCallPrompt(RsaKeyParameters foreignPublicKey, string foreignDisplayName, long timestamp) {
		new CallRequestPopupWindow(PublicKey, foreignPublicKey, foreignDisplayName, timestamp).Show(_context);
	}

	public async Task SendFriendRequest(RsaKeyParameters publicKey) => await FriendRequestRequest.Post(new FriendRequestPutPostRequest {
		ReceiverKey = publicKey.ToBase64String(),
		SenderKey = PublicKey.ToBase64String(),
		SenderSignature = Cryptography.Sign($"s{PublicKey.ToBase64String()}r{publicKey.ToBase64String()}", Constants.PrivateKey),
		Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
	});

	public void OnWindowActivated(object? sender, EventArgs e) => _isWindowActivated = true;

	public void OnWindowDeactivated(object? sender, EventArgs e) => _isWindowActivated = false;
}
