using System;
using Nockx.Model;

namespace Nockx.Services.WebSocketService;

public interface IWebSocketService {
	event Action<Message>? MessageReceived;
	event Action<long, long>? MessageDeleted;
	
	event Action<FriendRequest>? FriendRequestReceived;
	event Action<FriendRequest>? FriendRequestAccepted;
	event Action<long>? FriendRequestDeleted;

	event Action<User>? DisplayNameChanged;

	event Action<VoiceChat>? VoiceChatReceived;
	event Action<ulong, User>? VoiceChatJoined;
	event Action<ulong, long>? VoiceChatDisconnected;
	event Action<ulong>? VoiceChatClosed;

	long[] GetEntityVersions();
	void UpdateEntityVersion(EntityType type, long version);
}