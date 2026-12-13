using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.Message;
using Nockx.ApiModels.Response.Message;
using Nockx.ApiModels.WebSockets;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Model;
using Nockx.Services.ApiService;
using Nockx.Services.Providers;

namespace Nockx.ApiEndpoints;

public class MessageRequest(IApiService apiService, IEntityProvider<Chat> chatProvider, IEntityProvider<User> userProvider) {
	private const string DefaultEndpoint = "messages";
	
	public async Task<ApiResponse<Message>> Get(long id, NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<MessageGetResponse> response = await apiService.Get<MessageGetResponse>($"{DefaultEndpoint}/{id}", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<Message> {
			Success = response.Success,
			Response = response.Success ? await response.Response!.ToMessage(privateKey, chatProvider, userProvider, cancellationToken) : null
		};
	}
	
	public Task<ApiResponse<TypedWebSocketObject[]>> GetChanges(long version, NockxKey privateKey, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(version)] = version
		};
		
		return apiService.Get<TypedWebSocketObject[]>($"{DefaultEndpoint}/changes", privateKey, getVariables, cancellationToken: cancellationToken);
	}
	
	public async Task<ApiResponse<Message[]>> GetAll(NockxKey privateKey, long? lastMessageId = null, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(lastMessageId)] = lastMessageId
		};
		
		ApiResponse<MessageGetResponse[]> response = await apiService.Get<MessageGetResponse[]>($"{DefaultEndpoint}/all", privateKey, getVariables: getVariables, cancellationToken: cancellationToken);
		return new ApiResponse<Message[]> {
			Success = response.Success,
			Response = response.Success ? [.. (await Task.WhenAll(response.Response!.Select(mgr => mgr.ToMessage(privateKey, chatProvider, userProvider, cancellationToken)))).OfType<Message>()] : null
		};
	}

	public async Task<ApiResponse<Message[]>> GetFromChat(long chatId, NockxKey privateKey, long? lastMessageId = null, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(chatId)] = chatId,
			[nameof(lastMessageId)] = lastMessageId
		};
		
		ApiResponse<MessageGetResponse[]> response = await apiService.Get<MessageGetResponse[]>(DefaultEndpoint, privateKey, getVariables: getVariables, cancellationToken: cancellationToken);
		return new ApiResponse<Message[]> {
			Success = response.Success,
			Response = response.Success ? [.. (await Task.WhenAll(response.Response!.Select(mgr => mgr.ToMessage(privateKey, chatProvider, userProvider, cancellationToken)))).OfType<Message>()] : null
		};
	}

	public async Task<ApiResponse<Message>> GetLastReceived(NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<MessageGetResponse> response = await apiService.Get<MessageGetResponse>($"{DefaultEndpoint}/last-received", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<Message> {
			Success = response.Success,
			Response = response.Success ? await response.Response!.ToMessage(privateKey, chatProvider, userProvider, cancellationToken) : null
		};
	}

	public Task<ApiResponse<long>> Post(MessagePostRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post<long>(DefaultEndpoint, JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);

	// TODO: implement the attachment endpoint here
	
	public Task<bool> Delete(long id, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Delete($"{DefaultEndpoint}/{id}", privateKey, cancellationToken: cancellationToken);
}