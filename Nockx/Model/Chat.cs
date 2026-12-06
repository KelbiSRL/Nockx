using System.Collections.Generic;

namespace Nockx.Model;

public class Chat {
	public required long Id { get; init; }
	
	public HashSet<User> Members { get; } = [];
	
	public required bool IsGroupChat { get; init; }
}