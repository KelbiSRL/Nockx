using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using LessAnnoyingHttp;
using Nockx.Base;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;

namespace SecureChat.Util;

public static class ApiRequest {
	private static readonly RsaKeyParameters PrivateKey;

	static ApiRequest() {
		using StreamReader reader = File.OpenText(Constants.PrivateKeyFile);
		PemReader pemReader = new (reader);
		PrivateKey = (RsaKeyParameters) ((AsymmetricCipherKeyPair) pemReader.ReadObject()).Private;
	}
	
	public static async Task<T?> Get<T>(string endpoint, string vars, bool skipAuth = false) {
		Response response = await Http.GetAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}?{vars}", skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(vars, PrivateKey) }]);

		// TODO: error handling
		
		if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
			return (T) Convert.ChangeType(response.Body, typeof(T));

		return JsonSerializer.Deserialize<T>(response.Body);
	}

	public static async Task<T?> Post<T>(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PostAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, PrivateKey) }]);
		
		// TODO: error handling
		
		if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
			return (T) Convert.ChangeType(response.Body, typeof(T));

		return JsonSerializer.Deserialize<T>(response.Body);
	}
	
	public static async Task Post(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PostAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, PrivateKey) }]);
		
		// TODO: error handling
	}
	
	public static async Task<T?> Put<T>(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PutAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, PrivateKey) }]);
		
		// TODO: error handling
		
		if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
			return (T) Convert.ChangeType(response.Body, typeof(T));

		return JsonSerializer.Deserialize<T>(response.Body);
	}
	
	public static async Task Put(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.PutAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, PrivateKey) }]);
		
		// TODO: error handling
	}
	
	public static async Task Delete(string endpoint, string body, bool skipAuth = false) {
		Response response = await Http.DeleteAsync($"https://{Settings.GetInstance().Hostname}:3240/{endpoint}", body, skipAuth ? [] : [new Header { Name = "Signature", Value = Cryptography.Sign(body, PrivateKey) }]);
		
		// TODO: error handling
	}
}