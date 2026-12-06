using System.Threading;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;

namespace Nockx.Services.Retrievers;

public interface IEntityRetriever<T> {
	Task<T?> RetrieveByIdAsync(long id, NockxKey privateKey, CancellationToken cancellationToken = default);
	
	Task<T?> RetrieveByUnsignedIdAsync(ulong id, NockxKey privateKey, CancellationToken cancellationToken = default);
}