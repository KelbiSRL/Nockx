using System;
using System.Threading.Tasks;

namespace SecureChat.ClassExtensions;

public static class TaskExtension {
	public static async void CatchExceptions(this Task task) {
		try {
			await task;
		} catch (Exception e) {
			// TODO: log to file
			Console.WriteLine(e);
		}
	}
}