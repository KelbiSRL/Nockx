using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;

namespace Nockx.Services;

public class PersonalIdStore(UserRequest userRequest) {
	private Task<long>? _personalId;
	private readonly Lock _lock = new ();

	public Task<long> GetIdAsync(NockxKey privateKey, CancellationToken cancellationToken = default) {
		Task<long>? task = Volatile.Read(ref _personalId);
		if (task is not null)
			return task;
		
		lock (_lock) {
			return _personalId ??= RetrieveIdAsync(privateKey, cancellationToken);
		}
	}

	private async Task<long> RetrieveIdAsync(NockxKey privateKey, CancellationToken cancellationToken = default) {
		try {
			// Here it is very important that the called method remains one which authenticates using the public key and not the user id. Otherwise, this WILL lead to infinite recursion.
			ApiResponse<long> response = await userRequest.GetId(privateKey, cancellationToken);
			return response.Success ? response.Response : throw new HttpRequestException();
		} catch {
			lock (_lock) {
				_personalId = null;
			}

			throw;
		}
	}
}