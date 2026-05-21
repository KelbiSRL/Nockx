using System.Text.Json;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.Chat;
using Nockx.ApiModels.Response.Chat;
using SecureChat.Util;

namespace SecureChat.ApiEndpoints;

public static class ChatRequest {
	private const string DefaultEndpoint = "chats";
	
	public static async Task<ChatGetResponse[]> Get(string key, long timestamp) => await ApiRequest.Get<ChatGetResponse[]>(DefaultEndpoint, $"{nameof(key)}={key}&{nameof(timestamp)}={timestamp}") ?? [];

	public static async Task<long> Post(ChatPostRequest request) => await ApiRequest.Post<long>(DefaultEndpoint, JsonSerializer.Serialize(request));
}