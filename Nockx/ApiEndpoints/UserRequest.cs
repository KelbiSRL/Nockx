using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.User;
using Nockx.ApiModels.Response.User;
using Nockx.ApiModels.WebSockets;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;
using Nockx.ClassExtensions.ApiResponses;
using Nockx.Model;
using Nockx.Services.ApiService;

namespace Nockx.ApiEndpoints;

public class UserRequest(IApiService apiService) {
	public const string DefaultEndpoint = "users";

	public async Task<ApiResponse<User>> Get(long id, NockxKey privateKey, CancellationToken cancellationToken = default) {
		ApiResponse<UserGetResponse> response = await apiService.Get<UserGetResponse>($"{DefaultEndpoint}/{id}", privateKey, cancellationToken: cancellationToken);
		return new ApiResponse<User> {
			Success = response.Success,
			Response = response.Success ? response.Response!.ToUser() : null
		};
	}
	
	public Task<ApiResponse<TypedWebSocketObject[]>> GetChanges(long version, NockxKey privateKey, CancellationToken cancellationToken = default) {
		Dictionary<string, object?> getVariables = new () {
			[nameof(version)] = version
		};
		
		return apiService.Get<TypedWebSocketObject[]>($"{DefaultEndpoint}/changes", privateKey, getVariables, cancellationToken: cancellationToken);
	}

	public Task<ApiResponse<string>> GetDisplayName(long userId, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Get<string>($"{DefaultEndpoint}/{userId}/display-name", privateKey, cancellationToken: cancellationToken);
	
	public Task<ApiResponse<long>> Register(string displayName, NockxKey privateKey, CancellationToken cancellationToken = default) {
		CombinedSignature signature = privateKey.Sign(User.GetSigningData(displayName));
		RegisterUserPostRequest request = new () {
			DisplayName = displayName,
			DisplayNameSignatureRsa = Convert.ToBase64String(signature.RsaSignature),
			DisplayNameSignatureMlDsa = Convert.ToBase64String(signature.MlDsaSignature)
		};
		
		return apiService.Post<long>($"{DefaultEndpoint}/register", JsonSerializer.Serialize(request), privateKey, authenticateWithoutId: true, cancellationToken: cancellationToken);
	}

	public Task<ApiResponse<long>> GetId(NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Get<long>($"{DefaultEndpoint}/get-id", privateKey, authenticateWithoutId: true, cancellationToken: cancellationToken);
}