using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.VoiceChat;
using Nockx.ApiModels.Response.VoiceChat;
using Nockx.ApiModels.WebSockets;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Model;
using Nockx.Services.ApiService;
using Nockx.Services.Providers;

namespace Nockx.ApiEndpoints;

public class VoiceChatRequest(IApiService apiService, IEntityProvider<User> userProvider, IEntityProvider<VoiceChat> voiceChatProvider) {
	public const string DefaultEndpoint = "voice-chat";

	public async Task<ApiResponse<VoiceChat>> Get(ulong voiceChatId, NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<VoiceChatGetResponse> response = await apiService.Get<VoiceChatGetResponse>($"{DefaultEndpoint}/{voiceChatId}", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<VoiceChat> {
			Success = response.Success,
			Response = response.Success ? await response.Response!.ToVoiceChat(privateKey, userProvider, cancellationToken) : null
		};
	}
	
	public Task<ApiResponse<TypedWebSocketObject[]>> GetChanges(long version, NockxKey privateKey, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(version)] = version
		};
		
		return apiService.Get<TypedWebSocketObject[]>($"{DefaultEndpoint}/changes", privateKey, getVariables, cancellationToken: cancellationToken);
	}

	public async Task<ApiResponse<User>> GetUser(ulong voiceChatId, long userId, NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<VoiceChatUserGetResponse> response = await apiService.Get<VoiceChatUserGetResponse>($"{DefaultEndpoint}/{voiceChatId}/{userId}", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<User> {
			Success = response.Success,
			Response = response.Success ? await response.Response!.ToUser(voiceChatId, userId, privateKey, userProvider, voiceChatProvider, cancellationToken) : null
		};
	}
	
	public Task Join(ulong voiceChatId, VoiceChatJoinRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post($"{DefaultEndpoint}/{voiceChatId}/join", JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);

	public Task<ApiResponse<long>> Create(VoiceChatPostRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post<long>(DefaultEndpoint, JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);
	
	/// <returns><see cref="ApiResponse{T}">ApiResponse&lt;bool&gt;</see>:
	/// <list type="table">
	///		<item>
	///			<term><see cref="ApiResponse{bool}.Success">Success</see></term>
	///			<description><c>true</c> if request was completed successfully, <c>false</c> otherwise</description>
	///		</item>
	///		<item>
	///			<term><see cref="ApiResponse{bool}.Response">Response</see></term>
	///			<description><c>true</c> if this disconnect causes the voice chat to close, <c>false</c> otherwise</description>
	///		</item>
	/// </list>
	/// </returns>
	public Task<ApiResponse<bool>> Disconnect(ulong voiceChatId, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post<bool>($"{DefaultEndpoint}/{voiceChatId}/disconnect", string.Empty, privateKey, cancellationToken: cancellationToken);
}