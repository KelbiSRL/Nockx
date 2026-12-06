namespace Nockx.Services.ApiService;

public class ApiResponse<T> {
	public required bool Success {
		get => field & Response is not null;
		init;
	}

	public required T? Response { get; init; }
}