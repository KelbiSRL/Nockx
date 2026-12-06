using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;

namespace Nockx.Behaviors;

public class ScrollToBottomBehavior : Behavior<ScrollViewer> {
	private double _distanceFromBottom;
	private bool _isResized;

	protected override void OnAttached() {
		base.OnAttached();
		AssociatedObject!.ScrollChanged += OnScrollChanged;
		AssociatedObject.SizeChanged += OnSizeChanged;
		_distanceFromBottom = GetDistanceFromBottom();
	}

	protected override void OnDetaching() {
		AssociatedObject!.ScrollChanged -= OnScrollChanged;
		AssociatedObject.SizeChanged -= OnSizeChanged;
		base.OnDetaching();
	}

	private double GetDistanceFromBottom() => AssociatedObject!.ScrollBarMaximum.Y - AssociatedObject.Offset.Y;

	private void OnSizeChanged(object? sender, SizeChangedEventArgs e) {
		_isResized = true;
		ScrollViewer sv = AssociatedObject!;
		sv.Offset = sv.Offset.WithY(sv.ScrollBarMaximum.Y - _distanceFromBottom);
	}

	private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) {
		if (_isResized) {
			_isResized = false;
			return;
		}

		// Scroll to end when a message is added
		if (e.ExtentDelta.Y > 0 && _distanceFromBottom == 0) {
			AssociatedObject!.ScrollToEnd();
			return;
		}

		_distanceFromBottom = GetDistanceFromBottom();
	}
}