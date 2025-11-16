using MongoDB.Bson;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Data;
using StandRiseServer.MongoDB.Game;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace StandRiseServer.RpcServer
{
    public class ServerService
    {
        private TcpListener _server;

       /* public static string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
            throw new Exception("No network adapters with an IPv4 address in the system!");
        }*/
        public ServerService(int port)
		{
			BoltDatabaseManager.Init();
			//BoltMainDatabaseProvider.Instance = (BoltMainDatabaseProvider)BoltDatabaseManager.Connect(new BoltDatabaseInfo { DatabaseName = "Main", DatabaseType = BoltDatabaseType.Main, Address = "6.tcp.eu.ngrok.io", Port = "10418", Uri = "mongodb://6.tcp.eu.ngrok.io:10418/" });
			//BoltGameDatabaseProvider.Instance = (BoltGameDatabaseProvider)BoltDatabaseManager.Connect(new BoltDatabaseInfo { DatabaseName = "Inventory", DatabaseType = BoltDatabaseType.Game, Address = "6.tcp.eu.ngrok.io", Port = "18570", Uri = "mongodb://6.tcp.eu.ngrok.io:18570/" });
            BoltMainDatabaseProvider.Instance = (BoltMainDatabaseProvider)BoltDatabaseManager.Connect(new BoltDatabaseInfo { DatabaseName = "Main", DatabaseType = BoltDatabaseType.Main, Address = "127.0.0.1", Port = "2077", Uri = "mongodb://127.0.0.1:2077/" });
            BoltGameDatabaseProvider.Instance = (BoltGameDatabaseProvider)BoltDatabaseManager.Connect(new BoltDatabaseInfo { DatabaseName = "Inventory", DatabaseType = BoltDatabaseType.Game, Address = "127.0.0.1", Port = "1337", Uri = "mongodb://127.0.0.1:1337/" });
            _server = new TcpListener(IPAddress.Any, port);
			_server.Start();
			//Console.WriteLine("Address: " + GetLocalIPAddress() + ":" + port);
			
		}
		public async Task LoopClients()
		{
			while (true)
			{
				TcpClient newClient = await _server.AcceptTcpClientAsync();
				Task a = Task.Run(() => HandleNewClient(newClient));
			}
		}

		private async Task HandleNewClient(TcpClient client)
		{
			UserService user = new UserService(client);
			await user.HandleClient();
		}
	}
}
