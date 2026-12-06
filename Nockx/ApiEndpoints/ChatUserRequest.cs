using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.ChatUser;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.ApiService;

namespace Nockx.ApiEndpoints;

public class ChatUserRequest(IApiService apiService) {
	public const string DefaultEndpoint = "chat-user";
	
	public Task MarkAsRead(MarkAsReadRequest request, NockxKey privateKey, CancellationToken cancellationToken = default) => apiService.Post($"{DefaultEndpoint}/mark-as-read", JsonSerializer.Serialize(request), privateKey, cancellationToken: cancellationToken);
}