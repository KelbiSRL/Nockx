using System.Text;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;

namespace Nockx.Model;

public record User {
	public required long Id { get; init; }
	
	public required string DisplayName { get; init; }
	
	public required NockxPublicKey PublicKey { get; init; }
	
	// This is set at startup, so no null check should be necessary. If there is ever a NullReferenceException, it means there is an error in the code
	public static User Me { get; set; } = null!;

	public static byte[] GetSigningData(string displayName) => Encoding.UTF8.GetBytes($"user:displayname={displayName}");

	// TODO: there is a problem with this that if someone gets someone else to send a message which just says "displayname=<insert text here>" they could theoretically turn their display into that text
	public CombinedSignature Sign(NockxKey privateKey) => privateKey.Sign(GetSigningData(DisplayName));

	public bool Verify(CombinedSignature combinedSignature) => PublicKey.Verify(combinedSignature, Encoding.UTF8.GetBytes($"user:displayname={DisplayName}"));
}