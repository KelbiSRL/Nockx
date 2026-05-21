using System.Text.Json;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.MakeChatRead;
using SecureChat.Util;

namespace SecureChat.ApiEndpoints;

public static class MakeChatReadRequest {
	private const string DefaultEndpoint = "makeChatRead";
	
	public static async Task Post(MakeChatReadPostRequest request) => await ApiRequest.Post(DefaultEndpoint, JsonSerializer.Serialize(request));
}