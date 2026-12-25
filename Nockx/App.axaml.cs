using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Nockx.ApiEndpoints;
using Nockx.Audio;
using Nockx.Base.CryptographyTypes;
using Nockx.Util;
using OsNotifications;
using Nockx.Services;
using Nockx.Services.ApiService;
using Nockx.Services.Providers;
using Nockx.Services.WebSocketService;
using Nockx.ViewModels;
using Nockx.Views;

namespace Nockx;

public partial class App : Application {
	public const string Version = "v2.0-beta";

	public static IServiceProvider Services { get; private set; } = null!;
	
	private bool _doUpdate;
	private JsonObject _releaseFileObject;
	private readonly List<Timer> _timers = [];
	
	public override void Initialize() {
		Settings.LoadOrDefault(Constants.SettingsFile);
		
		GlobalPlaybackDevice.Initialize();
		Notifications.SetGuiApplication(true);
		Notifications.WindowsAudioSource = null;
		
		AvaloniaXamlLoader.Load(this);
	}

	public void AddTimer(Timer timer) => _timers.Add(timer);

	private Task CheckOrGenerateKeysAsync(CancellationToken cancellationToken = default) {
		if (!File.Exists(Constants.PrivateKeyFile))
			NockxKey.GenerateCombinedKeyFile();
		
		return RegisterUserAsync(cancellationToken);
	}

	public override void OnFrameworkInitializationCompleted() {
		ServiceCollection services = new ();

		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
			desktop.Exit += (_, _) => {
				GlobalPlaybackDevice.Close();
				_timers.ForEach(t => t.Dispose());
			};
			
			if (_doUpdate) {
				// desktop.MainWindow = new UpdateWindow();
				// ((UpdateWindow) desktop.MainWindow!).Update(_releaseFileObject).CatchExceptions();
			} else {
				services.AddHttpClient("api", client => {
					client.BaseAddress = new Uri("https://nockx.com:3240/");
				});

				services.AddHybridCache();

				services.AddScoped(typeof(IEntityProvider<>), typeof(CachedEntityProvider<>));
				
				services.AddSingleton<KeyStore>();
				
				services.AddSingleton<IApiService, ApiService>();
				services.AddSingleton<ChatRequest>();
				services.AddSingleton<ChatUserRequest>();
				services.AddSingleton<FriendRequestRequest>();
				services.AddSingleton<MessageRequest>();
				services.AddSingleton<UserRequest>();
				services.AddSingleton<VoiceChatRequest>();
				
				services.AddSingleton<PersonalIdStore>();
				services.AddSingleton(sp => new Lazy<PersonalIdStore>(sp.GetRequiredService<PersonalIdStore>));

				services.AddSingleton<WebSocketService>();
				services.AddSingleton<IWebSocketService>(sp => sp.GetRequiredService<WebSocketService>());
				services.AddHostedService(sp => sp.GetRequiredService<WebSocketService>());
				
				services.AddTransient<MainWindowViewModel>();
				Services = services.BuildServiceProvider();
				
				// TODO: if this can be done better, it should.
				Task.Run(async () => await CheckOrGenerateKeysAsync()).GetAwaiter().GetResult();
				
				desktop.MainWindow = new MainWindow {
					DataContext = Services.GetRequiredService<MainWindowViewModel>()
				};
			}
		}

		base.OnFrameworkInitializationCompleted();
	}

	private static async Task RegisterUserAsync(CancellationToken cancellationToken = default) {
		UserRequest userRequest = Services.GetRequiredService<UserRequest>();
		PersonalIdStore idStore = Services.GetRequiredService<PersonalIdStore>();
		KeyStore keyStore = Services.GetRequiredService<KeyStore>();
		using KeyStore.NockxKeyWrapper keyWrapper = keyStore.Acquire();

		try {
			await idStore.GetIdAsync(keyWrapper.PrivateKey, cancellationToken);
		} catch (HttpRequestException) {
			// TODO: error handling
			await userRequest.Register($"test{DateTime.UtcNow:yyyy-MM-dd_HH:mm:ss}", keyWrapper.PrivateKey, cancellationToken);
		}
	}
}