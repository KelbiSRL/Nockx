using System.Text.Json;

namespace Nockx.Util;

public static class Constants {
	public const string PrivateKeyFile = "private_key.pem";
	public const string SettingsFile = "settings.json";
	
	public static readonly JsonSerializerOptions IgnoreCase = new () { PropertyNameCaseInsensitive = true };
}