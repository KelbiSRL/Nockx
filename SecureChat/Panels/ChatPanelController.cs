using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Avalonia.Threading;
using Nockx.ApiModels.Request.MakeChatRead;
using Nockx.ApiModels.Request.Message;
using Nockx.ApiModels.Response.Message;
using Nockx.Base.ClassExtensions;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using SecureChat.ApiEndpoints;
using SecureChat.ApiModelExtensions.Response.Message;
using SecureChat.MessageCryptography;
using SecureChat.Model;
using SecureChat.Util;
using SecureChat.Windows;
using Message = SecureChat.Model.Message;

namespace SecureChat.Panels;

public class ChatPanelController {
	public Chat Chat;
	public string ForeignDisplayName = "";

	public readonly RsaKeyParameters PersonalPublicKey;
	private readonly RsaKeyParameters _privateKey;
	
	private readonly ChatPanel _context;
	
	private MainWindowModel? _mainWindowModel;

	public ChatPanelController(ChatPanel context) {
		_context = context;
		
		using (StreamReader reader = File.OpenText(Constants.PublicKeyFile)) {
			PemReader pemReader = new (reader);
			PersonalPublicKey = (RsaKeyParameters) pemReader.ReadObject();
		}
		
		using (StreamReader reader = File.OpenText(Constants.PrivateKeyFile)) {
			PemReader pemReader = new (reader);
			_privateKey = (RsaKeyParameters) ((AsymmetricCipherKeyPair) pemReader.ReadObject()).Private;
		}
	}

	public void AddAttachment(Stream stream, string fileName) {
		throw new NotImplementedException();
		
		// byte[] aesKey = new byte[Cryptography.AesKeyLength / 8];
		// Message message = Cryptography.Encrypt("hoi", PersonalPublicKey, Chat.Key, _privateKey, aesKeyOut: aesKey);
		// HttpClient client = new ();
		// client.BaseAddress = new Uri($"https://{Settings.GetInstance().Hostname}:3240/messages/attachment");
		//
		// HttpRequestMessage request = new () {
		// 	Method = HttpMethod.Post,
		// 	RequestUri = client.BaseAddress,
		// };
		//
		// MultipartFormDataContent form = new ();
		// form.Add(new StreamContent(new EncryptedStream(stream, aesKey, true)), "message.Attachment", Convert.ToHexString(Cryptography.EncryptWithAes(Encoding.UTF8.GetBytes(fileName), fileName.Length, aesKey)));
		//
		// form.Add(new StringContent(PersonalPublicKey.ToBase64String()), "message.Message.Sender.Key");
		// form.Add(new StringContent(_mainWindowModel.DisplayName), "message.Message.Sender.DisplayName");
		// form.Add(new StringContent(Chat.KeyString), "message.Message.Receiver.Key");
		// form.Add(new StringContent(ForeignDisplayName), "message.Message.Receiver.Key");
		// form.Add(new StringContent(Chat.Id.ToString()), "message.Message.ChatId");
		// form.Add(new StringContent(message.Body), "message.Message.Text");
		// form.Add(new StringContent(message.SenderEncryptedKey), "message.Message.SenderEncryptedKey");
		// form.Add(new StringContent(message.ReceiverEncryptedKey), "message.Message.ReceiverEncryptedKey");
		// form.Add(new StringContent(message.Signature), "message.Message.Signature");
		// form.Add(new StringContent(message.Timestamp.ToString()), "message.Message.Timestamp");
		//
		// request.Content = form;
		//
		// HttpResponseMessage response = client.Send(request);
	}
	
	public void SetMainWindowModel(MainWindowModel mainWindowModel) {
		if (_mainWindowModel != null)
			return;
		
		_mainWindowModel = mainWindowModel;
	}

	public async Task<Message[]> GetPastMessages(long lastMessageId = -1) {
		MessageGetResponse[] responseMessages = await MessageRequest.Get(HttpUtility.UrlEncode(PersonalPublicKey.ToBase64String()), Chat.Id, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), lastMessageId);
		return responseMessages.Select(responseMessage => responseMessage.DecryptToMessage()).Where(responseMessage => responseMessage is not null).ToArray()!;
	}
	
	public async Task<long> SendMessage(string message) {
		if (_mainWindowModel == null)
			throw new InvalidOperationException("SendMessage may not be called before _mainWindowModel is set using SetMainWindowModel");
		
		SentEncryptedMessage encryptedMessage = MessageCryptographer.Encrypt(message, Chat.Id, PersonalPublicKey, Chat.Key, _privateKey);
		
		return await MessageRequest.Post(new MessagePostRequest {
			ChatId = Chat.Id,
			ReceiverEncryptedKey = encryptedMessage.ForeignEncryptedKey,
			SenderEncryptedKey = encryptedMessage.PersonalEncryptedKey,
			SenderKey = PersonalPublicKey.ToBase64String(),
			Signature = encryptedMessage.Signature,
			Text = encryptedMessage.Text,
			Timestamp = encryptedMessage.Timestamp
		});
	}

	public async Task DeleteMessage(long id) {
		await MessageRequest.Delete(new MessageDeleteRequest {
			Id = id,
			Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
		});
		
		await Dispatcher.UIThread.InvokeAsync(() => _context.RemoveMessage(id));
	}

	public async Task SetChatRead() => await MakeChatReadRequest.Post(new MakeChatReadPostRequest {
		ChatId = Chat.Id,
		Key = PersonalPublicKey.ToBase64String(),
		Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
	});

	public void OnCallButtonClicked(object? sender, EventArgs e) => StartCall();

	private void StartCall() {
		MainWindow.Instance.CallPopupWindow = new CallPopupWindow(PersonalPublicKey, Chat.Key);
		MainWindow.Instance.CallPopupWindow.Show(MainWindow.Instance);
	}
}