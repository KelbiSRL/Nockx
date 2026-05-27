using System;
using System.Text.Json;
using System.Threading.Tasks;
using LessAnnoyingHttp;
using Nockx.Base;

namespace SecureChat.Util;

// TODO: Stack traces are lost with all this async code. If possible (probably not) fix this, so that errors are always logged properly with stacktraces to log files. Otherwise, at least log the full request.
public static class ApiRequest {
	public static async Task<T?> Get<T>(string endpoint, string vars, bool skipAuth = false) {
		Response response = await Http.GetAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}?{vars}", skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(vars, Constants.PrivateKey) }]);

		// TODO: error handling
		
		if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
			return (T) Convert.ChangeType(response.Body, typeof(T));

		return JsonSerializer.Deserialize<T>(response.Body, Constants.IgnoreCase);
	}

	public static async Task<T?> Post<T>(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PostAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, Constants.PrivateKey) }]);
		
		// TODO: error handling
		
		if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
			return (T) Convert.ChangeType(response.Body, typeof(T));

		return JsonSerializer.Deserialize<T>(response.Body, Constants.IgnoreCase);
	}
	
	public static async Task Post(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PostAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, Constants.PrivateKey) }]);
		
		// TODO: error handling
	}
	
	public static async Task<T?> Put<T>(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PutAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, Constants.PrivateKey) }]);
		
		// TODO: error handling
		
		if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
			return (T) Convert.ChangeType(response.Body, typeof(T));

		return JsonSerializer.Deserialize<T>(response.Body, Constants.IgnoreCase);
	}
	
	public static async Task Put(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PutAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, Constants.PrivateKey) }]);
		
		// TODO: error handling
	}
	
	public static async Task Delete(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.DeleteAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, Constants.PrivateKey) }]);
		
		// TODO: error handling
	}
}