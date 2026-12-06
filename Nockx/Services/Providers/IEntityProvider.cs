using System.Threading;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;

namespace Nockx.Services.Providers;

public interface IEntityProvider<T> {
	Task<T?> GetByIdAsync(long id, NockxKey privateKey, bool cachePermanently = false, CancellationToken cancellationToken = default);
	
	Task<T?> GetByUnsignedIdAsync(ulong id, NockxKey privateKey, bool cachePermanently = false, CancellationToken cancellationToken = default);
}