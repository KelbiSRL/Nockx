using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using LessAnnoyingHttp;
using Org.BouncyCastle.Crypto.Parameters;
using SecureChat.Audio;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nockx.Base;
using Nockx.Base.ClassExtensions;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.OpenSsl;
using SecureChat.Util;

namespace SecureChat.Windows;

public partial class CallRequestPopupWindow : PopupWindow {
	private readonly RsaKeyParameters _personalKey, _foreignKey, _privateKey;
	private readonly string _foreignDisplayName;
	private readonly long _timestamp;

	private bool _isAccepted, _isClosing;
	
	public CallRequestPopupWindow(RsaKeyParameters personalKey, RsaKeyParameters foreignKey, string foreignDiplayName, long timestamp) {
		using (StreamReader reader = File.OpenText(Constants.PrivateKeyFile)) {
			PemReader pemReader = new (reader);
			_privateKey = (RsaKeyParameters) ((AsymmetricCipherKeyPair) pemReader.ReadObject()).Private;
		}
		
		_personalKey = personalKey;
		_foreignKey = foreignKey;
		_foreignDisplayName = foreignDiplayName;
		_timestamp = timestamp;
		
		InitializeComponent();
	}

	private void InitializeComponent() {
		AvaloniaXamlLoader.Load(this);
		TextBlock nameTextBlock = this.FindControl<TextBlock>("CallerName")!;
		nameTextBlock.Text = _foreignDisplayName;

		Closing += OnClosing;
	}

	public void AcceptButton_OnClick(object? sender, RoutedEventArgs e) {
		_isAccepted = true;
		MainWindow.Instance.CallPopupWindow = new CallPopupWindow(_personalKey, _foreignKey, _timestamp);
		MainWindow.Instance.CallPopupWindow.Show(MainWindow.Instance);
		Close();
	}

	private async void OnClosing(object? sender, WindowClosingEventArgs e) {
		try {
			if (_isClosing)
				return;

			// Cancel window closing, so that it waits for this async method to be done. It has to be async because an HTTP request is triggered on it and that's not allowed on the UI thread
			e.Cancel = true;
			_isClosing = true;
			Sounds.Ringtone.StopRepeat();
			if (!_isAccepted) {
				long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
				JsonObject body = new () {
					["personalKey"] = _personalKey.ToBase64String(),
					["foreignKey"] = _foreignKey.ToBase64String(),
					["timestamp"] = timestamp
				};

				string bodyString = JsonSerializer.Serialize(body);
				Response response = await Http.DeleteAsync($"https://{Settings.GetInstance().Hostname}:3240/voiceChat/reject", bodyString, [new Header { Name = "Signature", Value = Cryptography.Sign(bodyString, _privateKey) }]);
			}

			Close();
		} catch (Exception ex) {
			Console.WriteLine(ex);
		}
	}

	public void RejectButton_OnClick(object? sender, RoutedEventArgs e) => Close();
}