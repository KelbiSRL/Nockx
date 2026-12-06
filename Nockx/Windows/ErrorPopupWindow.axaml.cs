using Avalonia.Controls;

namespace Nockx.Windows;

public partial class ErrorPopupWindow : PopupWindow {
	public ErrorPopupWindow(string message) {
		InitializeComponent();
		this.FindControl<TextBlock>("DisplayText")!.Text = message;
	}
}