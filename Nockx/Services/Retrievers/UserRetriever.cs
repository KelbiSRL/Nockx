using System;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;

namespace Nockx.Services.Retrievers;

public class UserRetriever(UserRequest userRequest) : IEntityRetriever<User> {
	public async Task<User?> RetrieveByIdAsync(long id, NockxKey privateKey, CancellationToken cancellationToken = default) => (await userRequest.Get(id, privateKey, cancellationToken)).Response;
	
	public Task<User?> RetrieveByUnsignedIdAsync(ulong id, NockxKey privateKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}