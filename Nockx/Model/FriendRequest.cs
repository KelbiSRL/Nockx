using System.Text;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;

namespace Nockx.Model;

public class FriendRequest {
	public required long Id { get; init; }
	
	public required User Sender { get; init; }
	
	public required User Receiver { get; init; }
	
	public required long Timestamp { get; init; }
	
	public required bool Accepted { get; set; }
	
	public CombinedSignature Sign(NockxKey privateKey) => privateKey.Sign(Encoding.UTF8.GetBytes($"friendrequest:receiver={Receiver.PublicKey}&timestamp={Timestamp}"));
	
	public bool Verify(CombinedSignature combinedSignature) => Sender.PublicKey.Verify(combinedSignature, Encoding.UTF8.GetBytes($"friendrequest:receiver={Receiver.PublicKey}&timestamp={Timestamp}"));
	
	public CombinedSignature SignAcceptance(NockxKey privateKey) => privateKey.Sign(Encoding.UTF8.GetBytes($"friendrequest:accept:sender={Sender.PublicKey}&timestamp={Timestamp}"));
	
	public bool VerifyAcceptance(CombinedSignature combinedSignature) => Receiver.PublicKey.Verify(combinedSignature, Encoding.UTF8.GetBytes($"friendrequest:accept:sender={Sender.PublicKey}&timestamp={Timestamp}"));
}