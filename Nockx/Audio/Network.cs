using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Nockx.Base;
using Nockx.Base.CryptographyTypes.Aes;
using Nockx.ClassExtensions;

namespace Nockx.Audio;

public class Network(Network.DataReceivedCallback dataReceivedCallback, IPEndPoint endpoint, Network.PingCallback pingCallback) {
	public delegate void DataReceivedCallback(IPEndPoint endPoint, byte[] data);
	public delegate void PingCallback(int port);

	public AesKey? Key { get; set; }
	
	private readonly UdpClient _socket = new ();

	public void Run() {
		Task.Run(async () => {
			IPEndPoint endPoint = new (IPAddress.Any, 0);
			
			try {
				string[] portAndHash;
				do {
					await _socket.SendAsync("PING"u8.ToArray(), 4, endpoint);

					// The port needs to be retrieved from the server, because in certain networks, the socket port here can differ from the socket port at the modem
					byte[] data = _socket.Receive(ref endPoint); // TODO: test what happens when the server doesn't respond
					portAndHash = Encoding.UTF8.GetString(data).Split(':');
				} while (Cryptography.Md5Hash(portAndHash[0]) != portAndHash[1]); // Verify port, because it's sent over UDP
				
				pingCallback(int.Parse(portAndHash[0]));
			} catch (Exception e) {
				Console.WriteLine(e);
			}
			
			while (true) try {
				byte[] data = _socket.Receive(ref endPoint);

				if (Key is null)
					continue;

				byte[] plainBytes = Key.Decrypt(data);

				dataReceivedCallback(endPoint, plainBytes);
			} catch (Exception e) {
				Console.WriteLine(e);
			}
		}).CatchExceptions();
	}

	public void Send(byte[] data, int length) {
		if (Key is null)
			return;

		byte[] cipherData = Key.Encrypt(data);
		
		_socket.Send(cipherData, cipherData.Length, endpoint);
	}
}