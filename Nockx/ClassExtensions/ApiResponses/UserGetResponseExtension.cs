using System;
using Nockx.ApiModels.Response.User;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;
using Nockx.Model;

namespace Nockx.ClassExtensions.ApiResponses;

public static class UserGetResponseExtension {
	public static User? ToUser(this UserGetResponse response) {
		User user = new () {
			Id = response.Id,
			DisplayName = response.DisplayName,
			PublicKey = new NockxPublicKey(response.Key)
		};

		CombinedSignature displayNameSignature = new () {
			RsaSignature = Convert.FromBase64String(response.DisplayNameSignatureRsa),
			MlDsaSignature = Convert.FromBase64String(response.DisplayNameSignatureMlDsa)
		};

		// TODO: since this only checks display name, this might be able to be changed to just setting the display name to unknown but still allowing the user to be created. Probably the id should also be signed for better security
		return user.Verify(displayNameSignature) ? user : null;
	}
}