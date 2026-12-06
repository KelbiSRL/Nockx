using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.Chat;
using Nockx.Base.CryptographyTypes;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.ClassExtensions.ApiResponses;

public static class ChatGetResponseExtension {
	public static async Task<Chat> ToChat(this ChatGetResponse response, NockxKey privateKey, IEntityProvider<User> userProvider, CancellationToken cancellationToken = default) {
		Chat chat = new () {
			Id = response.ChatId,
			IsGroupChat = response.IsGroupChat
		};
		
		// TODO: verify members (probably only necessary for group chats. for DMs, a friend request check should do)
		chat.Members.UnionWith((await Task.WhenAll(response.Members.Select(id => userProvider.GetByIdAsync(id, privateKey, cancellationToken: cancellationToken)))).OfType<User>());
		
		return chat;
	}
}