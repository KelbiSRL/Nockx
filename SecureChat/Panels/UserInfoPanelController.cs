using System;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using SecureChat.Util;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using Avalonia.Threading;
using Nockx.ApiModels.Request.DisplayName;
using Nockx.Base.ClassExtensions;
using SecureChat.ApiEndpoints;
using SecureChat.ClassExtensions;
using SecureChat.Windows;

namespace SecureChat.Panels;

public class UserInfoPanelController {
	public readonly RsaKeyParameters PublicKey;

	private readonly UserInfoPanel _context;
	private MainWindowModel? _mainWindowModel;

	public UserInfoPanelController(UserInfoPanel context) {
		_context = context;

		using (StreamReader reader = File.OpenText(Constants.PublicKeyFile)) {
			PemReader pemReader = new (reader);
			PublicKey = (RsaKeyParameters) pemReader.ReadObject();
		}
	}
	
	public void SetMainWindowModel(MainWindowModel mainWindowModel) {
		if (_mainWindowModel != null)
			return;
		
		_mainWindowModel = mainWindowModel;
		GetDisplayName().CatchExceptions();
	}

	private async Task GetDisplayName() {
		if (_mainWindowModel == null)
			throw new InvalidOperationException("GetDisplayName may not be called before _mainWindowModel is set using SetMainWindowModel");

		try {
			_mainWindowModel.DisplayName = await DisplayNameRequest.Get(HttpUtility.UrlEncode(PublicKey.ToBase64String()));
			await Dispatcher.UIThread.InvokeAsync(() => _context.DisplayNameTextBox.Text = _mainWindowModel.DisplayName);
		} catch (TimeoutException) {
			new ErrorPopupWindow($"Cannot retrieve display name ({Settings.GetInstance().Hostname})").Show(MainWindow.Instance); // TODO: figure out whether to move this error handling to the ApiRequest class
		}
	}

	public async Task SetDisplayName(string displayName) {
		if (_mainWindowModel == null)
			throw new InvalidOperationException("SetDisplayName may not be called before _mainWindowModel is set using SetMainWindowModel");

		await DisplayNameRequest.Put(new DisplayNamePutRequest {
			DisplayName = displayName,
			Key = PublicKey.ToBase64String(),
			Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
		});
	}
}
