using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;

namespace Nockx.ClassExtensions;

public static class HttpRequestMessageExtension {
	public static async Task AddAuthenticationHeaders(this HttpRequestMessage request, long? userId, NockxKey privateKey) {
		string nonce = Guid.NewGuid().ToString();
		string publicKey = privateKey.Public.ToString();
		string timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(); // TODO: In case of database entities, timestamp should be taken from the method parameter, as the timestamp will not only be used for server-side validation but also receiver-client-side validation
		
		if (userId is not null)
			request.Headers.Add("User", userId.ToString());
		else
			request.Headers.Add("PublicKey", publicKey);
		
		request.Headers.Add("Nonce", nonce);
		request.Headers.Add("Timestamp", timestamp);

		List<byte> data = [
			.. Encoding.UTF8.GetBytes(timestamp), (byte) '\n',
			.. Encoding.UTF8.GetBytes(nonce), (byte) '\n',
			.. Encoding.UTF8.GetBytes(request.Method.Method), (byte) '\n',
			.. Encoding.UTF8.GetBytes(Uri.UnescapeDataString(request.RequestUri!.AbsolutePath)), (byte) '\n'
		];

		if (!string.IsNullOrEmpty(request.RequestUri.Query)) {
			data.AddRange(Encoding.UTF8.GetBytes(request.RequestUri.Query[1..]));
			data.Add((byte) '\n');
		}
		
		if (request.Content is not null) {
			byte[] bodyHash = await SHA256.HashDataAsync(await request.Content.ReadAsStreamAsync());
			request.Headers.Add("Body-Hash", Convert.ToBase64String(bodyHash));
			data.AddRange(bodyHash);
		}

		CombinedSignature combinedSignature = privateKey.Sign([.. data]);
		
		request.Headers.Add("Signature-RSA", Convert.ToBase64String(combinedSignature.RsaSignature));
		request.Headers.Add("Signature-ML-DSA", Convert.ToBase64String(combinedSignature.MlDsaSignature));
	}
}