using System.Text.Json;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.Message;
using Nockx.ApiModels.Response.Message;
using SecureChat.Util;

namespace SecureChat.ApiEndpoints;

public static class MessageRequest {
	private const string DefaultEndpoint = "messages";

	public static async Task<MessageGetResponse[]> GetAll(string requestingUser, long timestamp, long? lastMessageId = null) => await ApiRequest.Get<MessageGetResponse[]>($"{DefaultEndpoint}/all", $"{nameof(requestingUser)}={requestingUser}&{nameof(timestamp)}={timestamp}" + (lastMessageId is null ? "" : $"&{nameof(lastMessageId)}={lastMessageId}")) ?? [];
	
	public static async Task<MessageGetResponse[]> Get(string requestingUser, long chatId, long timestamp, long? lastMessageId = null) => await ApiRequest.Get<MessageGetResponse[]>($"{DefaultEndpoint}", $"{nameof(requestingUser)}={requestingUser}&{nameof(chatId)}={chatId}&{nameof(timestamp)}={timestamp}" + (lastMessageId is null ? "" : $"&{nameof(lastMessageId)}={lastMessageId}")) ?? [];
	
	public static async Task<MessageGetResponse?> GetLastReceived(string requestingUser, long timestamp) => await ApiRequest.Get<MessageGetResponse>($"{DefaultEndpoint}/lastReceived", $"{nameof(requestingUser)}={requestingUser}&{nameof(timestamp)}={timestamp}");
	
	public static async Task<long> Post(MessagePostRequest request) => await ApiRequest.Post<long>(DefaultEndpoint, JsonSerializer.Serialize(request));
	
	// TODO: implement the attachment endpoint here
	
	public static async Task Delete(MessageDeleteRequest request) => await ApiRequest.Delete(DefaultEndpoint, JsonSerializer.Serialize(request));
}