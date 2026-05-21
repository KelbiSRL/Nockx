using System.Text.Json;
using System.Threading.Tasks;
using Nockx.ApiModels.Request.RegisterUser;
using SecureChat.Util;

namespace SecureChat.ApiEndpoints;

public static class RegisterUserRequest {
	private const string DefaultEndpoint = "registerUser";
	
	public static async Task Post(RegisterUserPostRequest request) => await ApiRequest.Post(DefaultEndpoint, JsonSerializer.Serialize(request));
}