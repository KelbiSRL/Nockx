using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.Chat;
using Nockx.ApiModels.Response.Chat;
using Nockx.ApiModels.WebSockets;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Model;
using Nockx.Services.ApiService;
using Nockx.Services.Providers;

namespace Nockx.ApiEndpoints;

public class ChatRequest(IApiService apiService, IEntityProvider<User> userProvider) {
	private const string DefaultEndpoint = "chats";
	
	public async Task<ApiResponse<Chat>> Get(long id, NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<ChatGetResponse> response = await apiService.Get<ChatGetResponse>($"{DefaultEndpoint}/{id}", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<Chat> {
			Success = response.Success,
			Response = response.Success ? await response.Response!.ToChat(privateKey, userProvider, cancellationToken) : null
		};
	}

	public Task<ApiResponse<TypedWebSocketObject[]>> GetChanges(long version, NockxKey privateKey, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(version)] = version
		};
		
		return apiService.Get<TypedWebSocketObject[]>($"{DefaultEndpoint}/changes", privateKey, getVariables, cancellationToken: cancellationToken);
	}
	
	public async Task<ApiResponse<Chat[]>> GetAll(NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<ChatGetResponse[]> response = await apiService.Get<ChatGetResponse[]>(DefaultEndpoint, privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<Chat[]> {
			Success = response.Success,
			Response = response.Success ? await Task.WhenAll(response.Response!.Select(cgr => cgr.ToChat(privateKey, userProvider, cancellationToken))) : null
		};
	}

	public Task<ApiResponse<long>> Post(ChatPostRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post<long>(DefaultEndpoint, JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);
}