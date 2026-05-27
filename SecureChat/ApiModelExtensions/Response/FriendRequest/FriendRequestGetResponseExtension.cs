using System;
using Nockx.ApiModels.Response.FriendRequest;
using Nockx.Base;
using Nockx.Base.ClassExtensions;

namespace SecureChat.ApiModelExtensions.Response.FriendRequest;

public static class FriendRequestGetResponseExtension {
	public static Util.FriendRequest? ToFriendRequest(this FriendRequestGetResponse response) {
		// TODO: there must be some kind of replay prevention. Timestamp should be fine as long as the server is trustworthy
		if (!Cryptography.Verify($"s{response.SenderKey}r{response.ReceiverKey}", response.SenderSignature, RsaKeyParametersExtension.FromBase64String(response.SenderKey), null, true))
			return null;

		if (!response.Accepted || response.ReceiverSignature is null || !Cryptography.Verify($"s{response.SenderKey}r{response.ReceiverKey}", response.ReceiverSignature, RsaKeyParametersExtension.FromBase64String(response.ReceiverKey), null, true))
			response.Accepted = false;

		// TODO: display names being null here leads to issues later on in the pipeline. Make sure they are not null or remove them altogether
		return new Util.FriendRequest {
			Accepted = response.Accepted,
			ReceiverKey = response.ReceiverKey,
			ReceiverName = response.ReceiverDisplayName ?? response.ReceiverKey, // TODO: display names have to be handled differently. Would even be better to just retrieve the account separately and get it from there (then cache it I guess)
			SenderKey = response.SenderKey,
			SenderName = response.SenderDisplayName ?? response.SenderKey,
			Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() // TODO: once again, timestamp.
		};
	}
}