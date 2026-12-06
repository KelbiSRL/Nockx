using System;
using System.Linq;
using System.Text;
using Nockx.Base.CryptographyTypes;
using Nockx.Base.NockxKeyDataStorageTypes;

namespace Nockx.Model;

public class Message {
	public required long Id { get; init; }
	
	public required long Timestamp { get; init; }
	
	public required Chat Chat { get; init; }
	
	public required string Body { get; init; }
	
	public required User Sender { get; init; }

	// TODO: for group chats, blockchains are needed to verify the receiver. you cannot just verify against all public keys, that does not make sense. better to verify the whole blockchain once, then verify the messages against the hash of the block that was relevant when the message was sent
	public CombinedSignature Sign(NockxKey privateKey) {
		if (Chat.IsGroupChat)
			throw new NotImplementedException();

		string personalKey = privateKey.Public.ToString();
		return privateKey.Sign(Encoding.UTF8.GetBytes($"message:receiverkey={Chat.Members.Select(u => u.PublicKey.ToString()).First(key => key != personalKey)}&body={Body}&timestamp={Timestamp}"));
	}

	public bool Verify(CombinedSignature combinedSignature) {
		if (Chat.IsGroupChat)
			throw new NotImplementedException();

		return Sender.PublicKey.Verify(combinedSignature, Encoding.UTF8.GetBytes($"message:receiverkey={Chat.Members.Select(u => u.PublicKey.ToString()).First(key => key != Sender.PublicKey.ToString())}&body={Body}&timestamp={Timestamp}"));
	}
}