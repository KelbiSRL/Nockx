using System.Text.Json;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.DisplayName;
using SecureChat.Util;

namespace SecureChat.ApiEndpoints;

public static class DisplayNameRequest {
	private const string DefaultEndpoint = "displayName";
	
	public static async Task<string> Get(string key) => await ApiRequest.Get<string>(DefaultEndpoint, $"{nameof(key)}={key}", true) ?? "";

	public static async Task Put(DisplayNamePutRequest request) => await ApiRequest.Put(DefaultEndpoint, JsonSerializer.Serialize(request));
}