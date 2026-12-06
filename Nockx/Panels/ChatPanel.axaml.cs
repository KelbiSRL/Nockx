using System;
using Avalonia.Controls;
using Avalonia.Input;
using Org.BouncyCastle.Crypto.Parameters;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Threading;
using Nockx.ClassExtensions;
using System.Threading.Tasks;
using System.Text;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Nockx.Base.ClassExtensions;
using Nockx.CustomControls;
using Nockx.Model;
using Message = Nockx.Base.Util.Message;
using Model_Message = Nockx.Model.Message;
using Spinner = Nockx.CustomControls.Spinner;

namespace Nockx.Panels;

public partial class ChatPanel : DockPanel, IContentPanel {
	private MainWindowModel? _mainWindowModel;
	
	private readonly ChatPanelController _controller;
	private readonly List<MessageItem> _messages = [];

	private StackPanel? _messagePanel;
	private ScrollViewer? _messageScrollView;
	private TextBlock? _headerUsernameTextBlock;
	private Button? _callButton;
	public Chat? Chat;

	private double _distanceScrolledFromBottom;

	private bool _isResized;
	private bool _isShowCalled;

	public ChatPanel() {
		_controller = new ChatPanelController(this);

		InitializeComponent();

		TextBox messageBox = this.FindControl<TextBox>("MessageBox")!;
		messageBox.KeyDown += (_, args) => {
			switch (args.Key) {
				case Key.Enter:
					if (messageBox.Text == null)
						return;
					if (_mainWindowModel == null)
						throw new InvalidOperationException("Cannot add message before _mainWindowModel is set using SetMainWindowModel");

					MessageItem messageItem = AddMessage(new Model_Message { Body = messageBox.Text, ChatId = Chat.Id, Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Id = -1, Sender = _controller.PersonalPublicKey.ToBase64String(), DisplayName = _mainWindowModel.DisplayName });
					Task.Run(async () => {
						if (messageItem is null)
							return;
						
						string messageBoxContent = await Dispatcher.UIThread.InvokeAsync(() => {
							string text = messageBox.Text;
							messageBox.Text = null;
							return text;
						});
						long messageId = await _controller.SendMessage(messageBoxContent);
						await Dispatcher.UIThread.InvokeAsync(() => messageItem.Id = messageId);
					}).CatchExceptions();
					break;
				case Key.CapsLock:
					if (messageBox.SelectionStart > messageBox.SelectionEnd)
						(messageBox.SelectionEnd, messageBox.SelectionStart) = (messageBox.SelectionStart, messageBox.SelectionEnd);
					
					StringBuilder sb = new (messageBox.Text[..messageBox.SelectionStart]); // TODO: this crashes on no selection, fix it
					for (int i = messageBox.SelectionStart; i < messageBox.SelectionEnd; i++) {
						if (messageBox.Text[i] <= 'z' && messageBox.Text[i] >= 'a')
							sb.Append((char) (messageBox.Text[i] + ('A' - 'a')));
						else if (messageBox.Text[i] <= 'Z' && messageBox.Text[i] >= 'A')
							sb.Append((char) (messageBox.Text[i] - ('A' - 'a')));
						else
							sb.Append(messageBox.Text[i]);
					}

					sb.Append(messageBox.Text[messageBox.SelectionEnd..]);

					messageBox.Text = sb.ToString();
					break;
			}
		};

		_messagePanel = this.FindControl<StackPanel>("MessagePanel")!;

		_messageScrollView = this.FindControl<ScrollViewer>("MessageScrollView")!;
		_distanceScrolledFromBottom = _messageScrollView.ScrollBarMaximum.Y - _messageScrollView.Offset.Y;
		_messageScrollView.ScrollChanged += (_, _) => {
			if (!_isResized)
				_distanceScrolledFromBottom = _messageScrollView.ScrollBarMaximum.Y - _messageScrollView.Offset.Y;
			else
				_isResized = false;
		};

		_headerUsernameTextBlock = this.FindControl<TextBlock>("HeaderForeignUsername")!;

		_callButton = this.FindControl<Button>("CallButton")!;
	}

	public void SetMainWindowModel(MainWindowModel mainWindowModel) {
		if (_mainWindowModel != null)
			return;
		
		_mainWindowModel = mainWindowModel;
		_controller.SetMainWindowModel(mainWindowModel);
	}
	
	public MessageItem? AddMessage(Model_Message message) {
		if (_messagePanel == null) {
			Console.WriteLine("Show was called before initialization. Not displaying anything");
			return null;
		}

		MessageItem messageItem = new (_controller.DeleteMessage) {
			Id = message.Id,
			IsPersonal = message.Sender == _controller.PersonalPublicKey.ToBase64String(),
			SenderName = message.DisplayName.Crop(32),
			Message = message.Body,
			Timestamp = message.Timestamp,
			PublicKey = message.Sender
		};

		if (message.Sender == _controller.Chat.KeyString && _controller.ForeignDisplayName != message.DisplayName) {
			_controller.ForeignDisplayName = message.DisplayName;
			_headerUsernameTextBlock!.Text = _controller.ForeignDisplayName.Crop(30);
		}

		_messages.Add(messageItem);
		_messagePanel.Children.Add(messageItem);
		
		// Scrolling to end twice is necessary, otherwise it does not always scroll to the end
		if (_distanceScrolledFromBottom == 0) {
			_messageScrollView!.ScrollToEnd();
			_messageScrollView.ScrollToEnd();
		}
		
		return messageItem;
	}

	private void AddAttachment(object? sender, RoutedEventArgs e) {
		Dispatcher.UIThread.Invoke(async () => {
			try {
				IReadOnlyList<IStorageFile> list = await MainWindow.Instance.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
					AllowMultiple = true
				});

				string fileName = list[0].Name;
				await using (Stream stream = await list[0].OpenReadAsync())
					_controller.AddAttachment(stream, fileName);
			} catch (Exception e) {
				Console.WriteLine(e);
			}
		});
	}

	private void OnSizeChanged(object? sender, SizeChangedEventArgs args) {
		_isResized = true;
		_messageScrollView!.Offset = _messageScrollView.Offset.WithY(_messageScrollView.ScrollBarMaximum.Y - _distanceScrolledFromBottom);
	}
	
	public void Show(MainWindow context) {
		if (_mainWindowModel == null)
			throw new InvalidOperationException("Show may not be called before _mainWindowModel is set using SetMainWindowModel");

		if (Chat == null)
			throw new InvalidOperationException("Show may not be called before the property Chat is set");
		
		// _messagePanel should never be null, because a user cannot open this panel before the UI is done.
		// However, in theory, when the program is loaded from a saved state, it is theoretically possible to trigger this. So this is just for debug.
		if (_messagePanel == null) {
			Console.WriteLine("Show was called before initialization. Retrying with delay");
			Dispatcher.UIThread.InvokeAsync(() => Show(context)); // Just call itself after UI has been initialized
			return;
		}
		
		_controller.Chat = _mainWindowModel.GetChat(Chat.Id)!;
		_headerUsernameTextBlock.Text = _controller.ForeignDisplayName.Crop(30);

		// If chat is unread, make it read
		if (!_mainWindowModel.GetChatReadStatus(Chat.Id)) {
			_mainWindowModel.SetChatReadStatus(Chat.Id, true);
			_controller.SetChatRead();
		}
		
		Spinner spinner = new () {
			Height = 128,
			Width = 128
		};
		_messagePanel.Children.Add(spinner);

		// Retrieve and decrypt messages in the background
		Task.Run(async () => {
			spinner.Spin();
			Message[] messages = await _controller.GetPastMessages();
			spinner.StopSpinning();
			await Dispatcher.UIThread.InvokeAsync(() => {
				_messagePanel.Children.Remove(spinner);
				messages.ToList().ForEach(message => AddMessage(message));
			});
		}).CatchExceptions();

		_callButton.Click += _controller.OnCallButtonClicked;

		context.SizeChanged += OnSizeChanged;

		_isShowCalled = true;
	}

	public void RemoveMessage(long id) {
		// TODO: maybe change to a binary search, since ids are always increasing
		for (int i = 0; i < _messages.Count; i++) {
			if (_messages[i].Id == id) {
				_messages.RemoveAt(i);
				_messagePanel.Children.RemoveAt(i);
			}
		}
	}

	public async Task<Model_Message[]> RetrieveUnretrievedMessages() {
		Model_Message[] messages = await _controller.GetPastMessages(_messages[^1].Id);
		await Dispatcher.UIThread.InvokeAsync(() => messages.ToList().ForEach(message => AddMessage(message)));
		
		return messages;
	}

	public void Unshow(MainWindow context) {
		if (!_isShowCalled)
			return;
		
		_messagePanel.Children.RemoveAll(_messages);
		_messages.Clear();

		_callButton.Click -= _controller.OnCallButtonClicked;
		
		context.SizeChanged -= OnSizeChanged;
	}

	public RsaKeyParameters GetForeignPublicKey() => _controller.Chat.Key;
}
