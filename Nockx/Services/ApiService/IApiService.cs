using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;

namespace Nockx.Services.ApiService;

public interface IApiService {
	Task<ApiResponse<T>> Get<T>(string relativeUri, NockxKey? privateKey, Dictionary<string, object?>? getVariables = null, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default);

	Task<bool> Delete(string relativeUri, NockxKey? privateKey, Dictionary<string, object?>? deleteVariables = null, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default);

	Task<ApiResponse<T>> Post<T>(string relativeUri, string requestBody, NockxKey? privateKey, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default);
	
	Task Post(string relativeUri, string requestBody, NockxKey? privateKey, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default);

	Task<ApiResponse<T>> Put<T>(string relativeUri, string requestBody, NockxKey? privateKey,  bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default);
}