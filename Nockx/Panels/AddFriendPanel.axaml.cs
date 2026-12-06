using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Nockx.Base.ClassExtensions;
using Nockx.Windows;
using Org.BouncyCastle.Crypto.Parameters;

namespace Nockx.Panels;

public partial class AddFriendPanel : StackPanel, IContentPanel {
	public delegate Task DataCallback(RsaKeyParameters publicKey);

	private readonly TextBox _keyTextBox;

	public AddFriendPanel() {
		InitializeComponent();

		_keyTextBox = this.FindControl<TextBox>("KeyTextBox")!;
	}

	public void SetOnEnter(DataCallback callback) {
		_keyTextBox.KeyDown += (_, args) => {
			if (args.Key == Key.Enter) {
				RsaKeyParameters rsaKeyParameters;
				try {
					rsaKeyParameters = RsaKeyParametersExtension.FromBase64String(_keyTextBox.Text);
				} catch (Exception) {
					new ErrorPopupWindow("The specified key is invalid").Show(MainWindow.Instance);
					return;
				}

				callback(rsaKeyParameters);
			}
		};
	}

	public void Show(MainWindow context) { }
}