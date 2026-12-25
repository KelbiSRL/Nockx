using Avalonia;
using System;
using System.IO;
using Nockx.Base;

namespace Nockx;

class Program {
	// Initialization code. Don't use any Avalonia, third-party APIs or any
	// SynchronizationContext-reliant code before AppMain is called: things aren't initialized
	// yet and stuff might break.
	[STAThread]
	public static void Main(string[] args) {
		// Set working directory, so that the application works in a macOS bundle
		Directory.SetCurrentDirectory(AppContext.BaseDirectory);
		Cryptography.InitSecureHeap();
		
		BuildAvaloniaApp()
			.StartWithClassicDesktopLifetime(args);
	}

	// Avalonia configuration, don't remove; also used by visual designer.
	public static AppBuilder BuildAvaloniaApp()
		=> AppBuilder.Configure<App>()
			.UsePlatformDetect()
			.WithInterFont()
			.LogToTrace();
}
