namespace SecureChat.Model;

public class Message {
	public required long Id, ChatId, Timestamp;
	public required string Body, Sender, DisplayName;
}