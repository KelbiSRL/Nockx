using System.Threading;

namespace Nockx.Util;

public class ThreadSafeEntityVersion(long initialVersion = -1) {
	private long _value = initialVersion;
	
	public long GetLastVersion() => Volatile.Read(ref _value);
	
	public void UpdateVersion(long lastVersion) {
		long currentVersion;
		do {
			currentVersion = Volatile.Read(ref _value);
			if (lastVersion <= currentVersion)
				return;
		} while (Interlocked.CompareExchange(ref _value, lastVersion, currentVersion) != currentVersion);
	}
}