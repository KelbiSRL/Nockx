using System;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiEndpoints;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;

namespace Nockx.Services.Retrievers;

public class VoiceChatRetriever(VoiceChatRequest voiceChatRequest) : IEntityRetriever<VoiceChat> {
	public Task<VoiceChat?> RetrieveByIdAsync(long id, NockxKey privateKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();
	
	public async Task<VoiceChat?> RetrieveByUnsignedIdAsync(ulong id, NockxKey privateKey, CancellationToken cancellationToken = default) => (await voiceChatRequest.Get(id, privateKey, cancellationToken)).Response;
}