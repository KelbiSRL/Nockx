using System;
using System.Threading;
using System.Threading.Tasks;
using Nockx.Base.CryptographyTypes;

namespace Nockx.Services;

public sealed class KeyStore : IDisposable {
	public sealed class NockxKeyWrapper(KeyStore context, NockxKey privateKey) : IDisposable {
		public NockxKey PrivateKey { get; } = privateKey;
	
		private KeyStore? _context = context;
	
		public void Dispose() => Interlocked.Exchange(ref _context, null)?.Release();
	}
	
	private readonly Lock _lock = new ();
	private readonly TimeSpan _gracePeriod = TimeSpan.FromSeconds(10); // TODO: make this configurable
	
	private NockxKey? _privateKey;
	private int _references;
	private ulong _generation;
	private bool _disposed;

	public NockxKeyWrapper Acquire() {
		lock (_lock) {
			ObjectDisposedException.ThrowIf(_disposed, this);
			
			_privateKey ??= NockxKey.ReadKeyFromFile(); // TODO: possibly make the key location configurable too. Definitely add an option for key encryption. However, then somehow the password would need to be stored too...
			_references++;
			_generation++;
			
			return new NockxKeyWrapper(this, _privateKey);
		}
	}
	
	private void Release() {
		lock (_lock) {
			if (--_references > 0)
				return;
			
			// If there are zero references to the key, start the grace period to dispose the key after
			ulong generation = _generation;
			_ = Task.Delay(_gracePeriod).ContinueWith(_ => Expire(generation));
		}
	}

	private void Expire(ulong generation) {
		lock (_lock) {
			// Dispose the key if no one is referencing the key (_references is 0) and no new reference was created (the current generation is the same as when expiry was requested)
			if (_references is not 0 || _generation != generation)
				return;
			
			_privateKey?.Dispose();
			_privateKey = null;
		}
	}
	
	public void Dispose() {
		lock (_lock) {
			_privateKey?.Dispose();
			_privateKey = null;
			_disposed = true;
		}
	}
}