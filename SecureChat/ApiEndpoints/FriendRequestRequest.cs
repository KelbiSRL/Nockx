using System.Text.Json;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.FriendRequest;
using Nockx.ApiModels.Response.FriendRequest;
using SecureChat.Util;

namespace SecureChat.ApiEndpoints;

public static class FriendRequestRequest {
	private const string DefaultEndpoint = "friendRequests";
	
	public static async Task<FriendRequestGetResponse[]> Get(string key, long timestamp) => await ApiRequest.Get<FriendRequestGetResponse[]>(DefaultEndpoint, $"{nameof(key)}={key}&{nameof(timestamp)}={timestamp}") ?? [];
	
	public static async Task<FriendRequestGetResponse[]> GetFriends(string key, long timestamp) => await ApiRequest.Get<FriendRequestGetResponse[]>($"{DefaultEndpoint}/friends", $"{nameof(key)}={key}&{nameof(timestamp)}={timestamp}") ?? [];

	public static async Task Post(FriendRequestPutPostRequest request) => await ApiRequest.Post(DefaultEndpoint, JsonSerializer.Serialize(request));
	
	public static async Task Accept(FriendRequestPutPostRequest request) => await ApiRequest.Put($"{DefaultEndpoint}/accept", JsonSerializer.Serialize(request));
	
	public static async Task Delete(FriendRequestDeleteRequest request) => await ApiRequest.Delete(DefaultEndpoint, JsonSerializer.Serialize(request));
}