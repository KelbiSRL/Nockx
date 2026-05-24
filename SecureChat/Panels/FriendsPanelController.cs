using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Nockx.ApiModels.Request.Chat;
using Nockx.ApiModels.Request.FriendRequest;
using Nockx.ApiModels.Response.FriendRequest;
using Nockx.Base;
using Nockx.Base.ClassExtensions;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using SecureChat.ApiEndpoints;
using SecureChat.ApiModelExtensions.Response.FriendRequest;
using SecureChat.Util;

namespace SecureChat.Panels;

public class FriendsPanelController {
	public RsaKeyParameters PersonalPublicKey {
		get {
			if (_personalPublicKey == null)
				throw new InvalidOperationException("FriendsPanelController PersonalPublicKey was not set before usage");

			return _personalPublicKey;
		}
		set => _personalPublicKey = value;
	}

	private RsaKeyParameters? _personalPublicKey;
	private readonly RsaKeyParameters _privateKey;

	public FriendsPanelController() {
		using (StreamReader reader = File.OpenText(Constants.PrivateKeyFile)) {
			PemReader pemReader = new (reader);
			_privateKey = (RsaKeyParameters) ((AsymmetricCipherKeyPair) pemReader.ReadObject()).Private;
		}
	}

	public async Task<List<FriendRequest>> GetFriendRequests() {
		FriendRequestGetResponse[] response = await FriendRequestRequest.Get(HttpUtility.UrlEncode(PersonalPublicKey.ToBase64String()), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		return response.Select(frgr => frgr.ToFriendRequest()).Where(fr => fr is not null).ToList()!;
	}
	
	public async Task<List<FriendRequest>> GetFriends() {
		FriendRequestGetResponse[] response = await FriendRequestRequest.GetFriends(HttpUtility.UrlEncode(PersonalPublicKey.ToBase64String()), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		// Here we filter for Accepted being true, because in theory it could be true in the server's database without a proper signature. Then it should not be included here (ToFriendRequest makes it false when there is no valid signature).
		return response.Select(frgr => frgr.ToFriendRequest()).Where(fr => fr is {Accepted: true}).ToList()!;
	}

	public async Task AcceptFriendRequest(FriendRequest friendRequest) => await FriendRequestRequest.Accept(new FriendRequestPutPostRequest {
		ReceiverKey = friendRequest.ReceiverKey,
		SenderKey = friendRequest.SenderKey,
		ReceiverSignature = Cryptography.Sign($"s{friendRequest.SenderKey}r{friendRequest.ReceiverKey}", Constants.PrivateKey), // TODO: put timestamp in here
		Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
	});

	public async Task DeleteFriendRequest(string foreignKey) => await FriendRequestRequest.Delete(new FriendRequestDeleteRequest {
		ForeignKey = foreignKey,
		PersonalKey = PersonalPublicKey.ToBase64String(),
		Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
	});

	public async Task<long> RegisterChat(string foreignKey) => await ChatRequest.Post(new ChatPostRequest {
		ForeignKey = foreignKey,
		PersonalKey = PersonalPublicKey.ToBase64String(),
		Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
	});
}