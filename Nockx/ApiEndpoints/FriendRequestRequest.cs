using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.FriendRequest;
using Nockx.ApiModels.Response.FriendRequest;
using Nockx.ApiModels.WebSockets;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Model;
using Nockx.Services.ApiService;
using Nockx.Services.Providers;

namespace Nockx.ApiEndpoints;

public class FriendRequestRequest(IApiService apiService, IEntityProvider<User> userProvider) {
	private const string DefaultEndpoint = "friend-requests";
	
	public async Task<ApiResponse<FriendRequest>> GetById(long id, NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<FriendRequestGetResponse> response = await apiService.Get<FriendRequestGetResponse>($"{DefaultEndpoint}/{id}", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<FriendRequest> {
			Success = response.Success,
			Response = response.Success ? await response.Response!.ToFriendRequest(privateKey, userProvider, cancellationToken) : null
		};
	}

	public Task<ApiResponse<TypedWebSocketObject[]>> GetChanges(long version, NockxKey privateKey, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(version)] = version
		};
		
		return apiService.Get<TypedWebSocketObject[]>($"{DefaultEndpoint}/changes", privateKey, getVariables, cancellationToken: cancellationToken);
	}
	
	public async Task<ApiResponse<FriendRequest[]>> Get(NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<FriendRequestGetResponse[]> response = await apiService.Get<FriendRequestGetResponse[]>(DefaultEndpoint, privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<FriendRequest[]> {
			Success = response.Success,
			Response = response.Success ? [.. (await Task.WhenAll(response.Response!.Select(frgr => frgr.ToFriendRequest(privateKey, userProvider, cancellationToken)))).OfType<FriendRequest>()] : null
		};
	}

	public async Task<ApiResponse<User[]>> GetFriends(NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<FriendRequestGetResponse[]> response = await apiService.Get<FriendRequestGetResponse[]>($"{DefaultEndpoint}/friends", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<User[]> {
			Success = response.Success,
			Response = response.Success ? [.. (await Task.WhenAll(response.Response!.Select(frgr => frgr.ToUser(privateKey, userProvider, cancellationToken)))).OfType<User>()] : null
		};
	}

	public Task<ApiResponse<long>> Post(FriendRequestPostRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post<long>(DefaultEndpoint, JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);

	public Task Accept(FriendRequestAcceptRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post($"{DefaultEndpoint}/accept", JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);
	
	public Task Delete(long id, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Delete($"{DefaultEndpoint}/{id}", privateKey, cancellationToken: cancellationToken);
}