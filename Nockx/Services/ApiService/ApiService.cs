using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;
using Nockx.ClassExtensions;
using Nockx.Util;

namespace Nockx.Services.ApiService;

// TODO: Stack traces are lost with all this async code. If possible (probably not) fix this, so that errors are always logged properly with stacktraces to log files. Otherwise, at least log the full request.
public class ApiService(IHttpClientFactory httpClientFactory, Lazy<PersonalIdStore> personalIdStore) : IApiService {
	private static string FormatUrlVariables(Dictionary<string, object?>? variables) {
		if (variables is null || variables.Count is 0)
			return "";
		
		StringBuilder builder = new ("?");
		foreach (KeyValuePair<string, object?> entry in variables) {
			if (entry.Value is null)
				continue;
				
			builder.Append($"{entry.Key}={entry.Value}&");
		}

		// This removes the last character, which is a trailing ampersand when the dictionary contains at least one entry with a non-null value, or it is a question mark when the dictionary only contains entries with null values, which then turns the result into an empty string
		builder.Remove(builder.Length - 1, 1);
		
		return builder.ToString();
	}
	
	public async Task<ApiResponse<T>> Get<T>(string relativeUri, NockxKey? privateKey, Dictionary<string, object?>? getVariables = null, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default) {
		if (!skipAuth && privateKey is null)
			throw new ArgumentNullException(nameof(privateKey), $"{nameof(privateKey)} is not allowed to be null when {nameof(skipAuth)} is false");
		
		using HttpClient client = httpClientFactory.CreateClient("api");
		
		using HttpRequestMessage request = new (HttpMethod.Get, new Uri(client.BaseAddress!, relativeUri + FormatUrlVariables(getVariables)));
		if (!skipAuth)
			await request.AddAuthenticationHeaders(authenticateWithoutId ? null : await personalIdStore.Value.GetIdAsync(privateKey!, cancellationToken), privateKey!);

		using HttpResponseMessage responseMsg = await client.SendAsync(request, cancellationToken);
		string body = await responseMsg.Content.ReadAsStringAsync(cancellationToken);
		
		// TODO: error/status code handling

		T? parsedResponse;

		try {
			if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
				parsedResponse = (T) Convert.ChangeType(body, typeof(T));
			else
				parsedResponse = JsonSerializer.Deserialize<T>(body, Constants.IgnoreCase);
		} catch (Exception) {
			// TODO: error handling here too + all other possible exceptions
			return new ApiResponse<T> {
				Success = false,
				Response = default
			};
		}

		if (parsedResponse is null) {
			// TODO: error handling
		}
		
		return new ApiResponse<T> {
			Success = true,
			Response = parsedResponse
		};
	}
	
	public async Task<bool> Delete(string relativeUri, NockxKey? privateKey, Dictionary<string, object?>? deleteVariables = null, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default) {
		if (!skipAuth && privateKey is null)
			throw new ArgumentNullException(nameof(privateKey), $"{nameof(privateKey)} is not allowed to be null when {nameof(skipAuth)} is false");
		
		using HttpClient client = httpClientFactory.CreateClient("api");
	
		using HttpRequestMessage request = new (HttpMethod.Delete, new Uri(client.BaseAddress!, relativeUri + FormatUrlVariables(deleteVariables)));
		if (!skipAuth)
			await request.AddAuthenticationHeaders(authenticateWithoutId ? null : await personalIdStore.Value.GetIdAsync(privateKey!, cancellationToken), privateKey!);

		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		string body = await response.Content.ReadAsStringAsync(cancellationToken);
		
		// TODO: error/status code handling
		if (!response.IsSuccessStatusCode)
			return false;

		return true;
	}

	private async Task<ApiResponse<T>> BodyRequest<T>(HttpMethod method, string relativeUri, string requestBody, NockxKey? privateKey, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default) {
		if (!skipAuth && privateKey is null)
			throw new ArgumentNullException(nameof(privateKey), $"{nameof(privateKey)} is not allowed to be null when {nameof(skipAuth)} is false");
		
		using HttpClient client = httpClientFactory.CreateClient("api");

		using StringContent content = new (
			requestBody,
			Encoding.UTF8,
			"application/json"
		);
		
		// TODO: set BaseAddress
		using HttpRequestMessage request = new (method, new Uri(client.BaseAddress!, relativeUri));
		if (!string.IsNullOrEmpty(requestBody))
			request.Content = content;
		
		if (!skipAuth)
			await request.AddAuthenticationHeaders(authenticateWithoutId ? null : await personalIdStore.Value.GetIdAsync(privateKey!, cancellationToken), privateKey!);

		using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
		string body = await response.Content.ReadAsStringAsync(cancellationToken);
		
		// TODO: error/status code handling

		T? parsedResponse;

		try {
			if (Type.GetTypeCode(typeof(T)) is >= TypeCode.SByte and <= TypeCode.Decimal)
				parsedResponse = (T) Convert.ChangeType(body, typeof(T));
			else
				parsedResponse = JsonSerializer.Deserialize<T>(body, Constants.IgnoreCase);
		} catch (Exception) {
			// TODO: error handling here too + all other possible exceptions
			return new ApiResponse<T> {
				Success = false,
				Response = default
			};
		}

		if (parsedResponse is null) {
			// TODO: error handling
		}
		
		return new ApiResponse<T> {
			Success = true,
			Response = parsedResponse
		};
	}

	public Task<ApiResponse<T>> Post<T>(string relativeUri, string requestBody, NockxKey? privateKey, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default) => BodyRequest<T>(HttpMethod.Post, relativeUri, requestBody, privateKey, skipAuth, authenticateWithoutId, cancellationToken);

	public Task Post(string relativeUri, string requestBody, NockxKey? privateKey, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default) => Post<string>(relativeUri, requestBody, privateKey, skipAuth, authenticateWithoutId, cancellationToken);

	public Task<ApiResponse<T>> Put<T>(string relativeUri, string requestBody, NockxKey? privateKey, bool skipAuth = false, bool authenticateWithoutId = false, CancellationToken cancellationToken = default) => BodyRequest<T>(HttpMethod.Put, relativeUri, requestBody, privateKey, skipAuth, authenticateWithoutId, cancellationToken);
}