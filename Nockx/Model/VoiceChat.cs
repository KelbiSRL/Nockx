using System.Collections.Generic;
using System.Linq;
using System.Text;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.CryptographyTypes.Aes;
using Nockx.Base.NockxKeyDataStorageTypes;

namespace Nockx.Model;

public class VoiceChat {
	public required ulong Id { get; init; }
	
	public required User Creator { get; init; }
	
	public required User[] OtherMembers { get; init; }
	
	public required AesKey Key { get; init; }
	
	public required List<User> ConnectedUsers { get; init; }
	
	public required long Timestamp { get; init; }

	public CombinedSignature Sign(NockxKey privateKey) => privateKey.Sign(Encoding.UTF8.GetBytes($"voicechat:receiverkey={OtherMembers.Select(u => u.PublicKey.ToString()).First(key => key != privateKey.Public.ToString())}&timestamp={Timestamp}"), [Key]);
	
	// TODO: Same thing as for group chats. It should sign the block of the blockchain. Therefore, a voice chat always has to be linked to a chat 
	public bool Verify(CombinedSignature combinedSignature) => Creator.PublicKey.Verify(combinedSignature, Encoding.UTF8.GetBytes($"voicechat:receiverkey={OtherMembers.Select(u => u.PublicKey.ToString()).First(key => key != Creator.PublicKey.ToString())}&timestamp={Timestamp}"), [Key]);
	
	// TODO: ID should not be necessary here
	public CombinedSignature SignJoin(NockxKey privateKey) => privateKey.Sign(Encoding.UTF8.GetBytes($"voicechat:join:id={Id}&creator={Creator.PublicKey}&timestamp={Timestamp}"), [Key]);
	
	public bool VerifyJoin(CombinedSignature combinedSignature, NockxPublicKey publicKey) => publicKey.Verify(combinedSignature, Encoding.UTF8.GetBytes($"voicechat:join:id={Id}&creator={Creator.PublicKey}&timestamp={Timestamp}"), [Key]);
}