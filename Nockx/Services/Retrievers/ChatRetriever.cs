using System;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;

namespace Nockx.Services.Retrievers;

public class ChatRetriever(ChatRequest chatRequest) : IEntityRetriever<Chat> {
	public async Task<Chat?> RetrieveByIdAsync(long id, NockxKey privateKey, CancellationToken cancellationToken = default) => (await chatRequest.Get(id, privateKey, cancellationToken)).Response;
	
	public Task<Chat?> RetrieveByUnsignedIdAsync(ulong id, NockxKey privateKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
}