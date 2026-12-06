using System;
using System.Threading;
using System.Threading.Tasks;
using Nockx.ApiModels.Response.FriendRequest;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;
using Nockx.Model;
using Nockx.Services.Providers;

namespace Nockx.ClassExtensions.ApiResponses;

public static class FriendRequestGetResponseExtension {
	extension (FriendRequestGetResponse response) {
		public async Task<FriendRequest?> ToFriendRequest(NockxKey privateKey, IEntityProvider<User> userProvider, CancellationToken cancellationToken = default) {
			FriendRequest friendRequest = new () {
				Id = response.Id,
				Sender = await userProvider.GetByIdAsync(response.SenderId, privateKey, cancellationToken: cancellationToken),
				Receiver = await userProvider.GetByIdAsync(response.ReceiverId, privateKey, cancellationToken: cancellationToken),
				Timestamp = response.Timestamp,
				Accepted = response.Accepted
			};

			if (response.SenderId != User.Me.Id && response.ReceiverId != User.Me.Id)
				return null;

			CombinedSignature combinedSignature = new () {
				RsaSignature = Convert.FromBase64String(response.SenderSignatureRsa),
				MlDsaSignature = Convert.FromBase64String(response.SenderSignatureMlDsa)
			};

			if (!friendRequest.Verify(combinedSignature))
				return null;

			if (!friendRequest.Accepted)
				return friendRequest;
		
			if (response.ReceiverSignatureRsa is null || response.ReceiverSignatureMlDsa is null) {
				friendRequest.Accepted = false;
				return friendRequest;
			}

			CombinedSignature acceptanceSignature = new () {
				RsaSignature = Convert.FromBase64String(response.ReceiverSignatureRsa),
				MlDsaSignature = Convert.FromBase64String(response.ReceiverSignatureMlDsa)
			};

			if (friendRequest.VerifyAcceptance(acceptanceSignature))
				friendRequest.Accepted = false;
		
			return friendRequest;
		}

		public async Task<User?> ToUser(NockxKey privateKey, IEntityProvider<User> userProvider, CancellationToken cancellationToken = default) {
			FriendRequest? friendRequest = await response.ToFriendRequest(privateKey, userProvider, cancellationToken);
			if (friendRequest is not { Accepted: true })
				return null;

			return friendRequest.Sender.Id == User.Me.Id ? friendRequest.Receiver : friendRequest.Sender;
		}
	}
}