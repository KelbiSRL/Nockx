using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Hybrid;
using Nockx.Base.CryptographyTypes;
using Nockx.Services.Retrievers;

namespace Nockx.Services.Providers;

public class CachedEntityProvider<T>(HybridCache cache, IEntityRetriever<T> entityRetriever) : IEntityProvider<T> where T : class {
	public async Task<T?> GetByIdAsync(long id, NockxKey privateKey, bool cachePermanently = false, CancellationToken cancellationToken = default) {
		string key = $"{typeof(T).Name}_{id}"; 
		
		T? entity = await cache.GetOrCreateAsync(
			key,
			async token => await entityRetriever.RetrieveByIdAsync(id, privateKey, token),
			new HybridCacheEntryOptions { Expiration = cachePermanently ? TimeSpan.MaxValue : TimeSpan.FromHours(1) },
			cancellationToken: cancellationToken);

		// Between creation and removal, someone could call this and get a cached null back, but null values should be handled by the caller anyway, so no problem.
		
		if (entity is null)
			await cache.RemoveAsync(key, cancellationToken);

		return entity;
	}
	
	public async Task<T?> GetByUnsignedIdAsync(ulong id, NockxKey privateKey, bool cachePermanently = false, CancellationToken cancellationToken = default) {
		string key = $"{typeof(T).Name}_{id}"; 
		
		T? entity = await cache.GetOrCreateAsync(
			key,
			async token => await entityRetriever.RetrieveByUnsignedIdAsync(id, privateKey, token),
			new HybridCacheEntryOptions { Expiration = cachePermanently ? TimeSpan.MaxValue : TimeSpan.FromHours(1) },
			cancellationToken: cancellationToken);

		// Between creation and removal, someone could call this and get a cached null back, but null values should be handled by the caller anyway, so no problem.
		
		if (entity is null)
			await cache.RemoveAsync(key, cancellationToken);

		return entity;
	}
}