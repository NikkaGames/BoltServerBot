using Axlebolt.RpcSupport.Protobuf;
using Google.Protobuf;
using MongoDB.Bson;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.RpcServer.Api;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using StandRiseServer.MongoDB.Game;

namespace StandRiseServer.RpcServer
{
    public class UserService
    {
        private bool _pongSignal = true;

        private static readonly object StateLock = new object();

        private readonly Stopwatch _pingPongWatch = new Stopwatch();
        private readonly Stopwatch _test = new Stopwatch();

        private bool clientConnected = false;

        private Dictionary<string, RpcClass> GetClass = new Dictionary<string, RpcClass>();
        
        public int Timeout { get; set; } = 11000;
        public UserService(TcpClient client)
        {
            if (client == null)
            {
                throw new NullReferenceException("tcpClient");
            }
            this.TcpClient = client;
            this._requestes = new ConcurrentQueue<RpcRequest>();
            _reponses = new ConcurrentQueue<ResponseMessage>();
            clientConnected = true;
            Init();
        }
        private void Init()
        {
            GetClass.Add("HandshakeRemoteService", new HandshakeRemoteService(this));
            GetClass.Add("GoogleAuthRemoteService", new GoogleAuthRemoteService(this));
            GetClass.Add("PlayerRemoteService", new PlayerRemoteService(this));
            GetClass.Add("GameSettingsRemoteService", new GameSettingsRemoteService(this));
            GetClass.Add("PlayerStatsRemoteService", new PlayerStatsRemoteService(this));
            GetClass.Add("StorageRemoteService", new StorageRemoteService(this));
            GetClass.Add("InventoryRemoteService", new InventoryRemoteService(this));
            GetClass.Add("MatchmakingRemoteService", new MatchmakingRemoteService(this));
            GetClass.Add("FriendsRemoteService", new FriendsRemoteService(this));
            GetClass.Add("AvatarRemoteService", new FriendsRemoteService(this));
            GetClass.Add("TestAuthRemoteService", new TestAuthRemoteService(this));
            GetClass.Add("GameServerStatsRemoteService", new GameServerStatsRemoteService(this));
            GetClass.Add("GameServerRemoteService", new GameServerRemoteService(this));
            GetClass.Add("GameServerPlayerRemoteService", new GameServerPlayerRemoteService(this));
            GetClass.Add("GameEventRemoteService", new GameEventRemoteService(this));
        }
        public void InitEventSenders(string playerId)
        {
            _test.Start();
            StaticClasses.EventSenders.Add(playerId, new List<IEventSender> { new FriendsRemoteEventSender(this), new MatchmakingEventSender(this) });
        }
        private bool PingPong()
        {
            if (_pongSignal && !_pingPongWatch.IsRunning)
            {
                return true;
            }
            if (_pongSignal && _pingPongWatch.IsRunning)
            {
                _pingPongWatch.Reset();
                return true;
            }
            if (!_pingPongWatch.IsRunning)
            {
                _pingPongWatch.Start();
            }
            return _pingPongWatch.ElapsedMilliseconds < Timeout;
        }
        private bool MonitoringUpdate()
        {
            lock (StateLock)
            {
                bool flag = TcpClient.Client.Connected && clientConnected;
                bool flag2 = PingPong();
                if (!flag2 && Logger.LogDebug)
                {
                    Logger.Debug("PingPong failed");
                }
                if (flag && flag2)
                {
                    return true;
                }
                return false;
            }
        }

        public async Task HandleClient()
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            try
            {
                clientConnected = true;
                _pongSignal = true;
                _pingPongWatch.Reset();
                Receive();
                while (clientConnected)
                {
                    clientConnected = MonitoringUpdate();
                    if (!clientConnected)
                    {
                        Logger.Debug("Disconnect");
                        stopwatch.Reset();
                        CloseTcpClient();
                        SaveAndRemoveUser();
                        return;
                    }
                    if (_reponses.TryDequeue(out ResponseMessage response))
                    {
                        await Task.Run(() => SendResponce(response)).ConfigureAwait(false);
                        continue;
                    }
                    if (_requestes.TryDequeue(out RpcRequest request))
                    {
                        await Task.Run(() => GetAndSendResponse(request)).ConfigureAwait(false);
                        continue;
                    }
                    if (stopwatch.ElapsedMilliseconds > Timeout)
                    {
                        stopwatch.Reset();
                        stopwatch.Start();
                        _pongSignal = false;
                    }
                    await Task.Delay(500).ConfigureAwait(false);
                }
            }
            catch (System.Exception ex)
            {
                stopwatch.Reset();
                Console.WriteLine("Error occurred while handling client: {0}", ex.ToString());
                CloseTcpClient();
            }
            Logger.Debug("Disconnect");
            stopwatch.Reset();
            CloseTcpClient();
            SaveAndRemoveUser();
        }
        public async Task Receive()
        {
            await Task.Run(() => ReceiveCheck());
        }
        public async Task ReceiveCheck()
        {
            while (clientConnected)
            {
                try
                {
                    if (clientConnected)
                    {
                        int num = await ReceiveResponseSizeAsync();
                        if (num >= 100000000)
                        {
                            Process process = new Process();
                            process.StartInfo.FileName = "iptables";
                            process.StartInfo.Arguments = $"-A INPUT -s {((IPEndPoint)TcpClient.Client.RemoteEndPoint).Address} -j DROP";
                            process.StartInfo.UseShellExecute = false;
                            process.StartInfo.RedirectStandardOutput = true;
                            process.Start();
                            Logger.Error("DDos Detected!!");
                            clientConnected = false;
                            break;
                        }
                        if (num != 0)
                        {
                            if (Logger.LogDebug)
                            {
                                Logger.Debug($"Response size received {num} bytes");
                            }
                            byte[] bytes = new byte[num];
                            for (int i = 0; i < num; i++)
                            {
                                bytes[i] = await ReceiveByteAsync();
                            }
                            if (bytes.Length > 1)
                            {
                                this.ReceiveRequest(bytes);
                            }
                            else
                            {
                                SendPong();
                            }
                        }
                        else
                        {
                            SendPong();
                        }
                        await Task.Delay(50);
                        continue;
                    }
                    break;
                }
                catch (ReceiveException)
                {
                    clientConnected = false;
                    break;
                }
                catch (ObjectDisposedException)
                {
                    clientConnected = false;
                    break;
                }
                catch (System.Exception ex)
                {
                    Logger.Exception(ex);
                    clientConnected = false;
                    break;
                }
            }
        }

        private void CloseTcpClient()
        {
            Logger.Debug("Closing TcpClient");
            try
            {
                this.TcpClient.GetStream().Close();
            }
            catch (System.Exception msg)
            {
                Logger.Debug(msg);
            }
            finally
            {
                this.TcpClient.Close();
            }
        }
        private void SaveAndRemoveUser()
        {
            if (StaticClasses.Users.ContainsKey(TcpClient))
            {
                _test.Stop();
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                string playerId = StaticClasses.Users[TcpClient];
                boltMain.AddPlayerTime(ObjectId.Parse(playerId), (int)_test.Elapsed.TotalMinutes);
                PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(playerId));
                RpcServer.PlayerStatus stat = StaticClasses.PlayersStatus[playerId];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    lobby.RemoveLobbyAny(playerDocument.GetBoltFriend());
                    StaticClasses.Lobbies[stat.playInGame.lobbyId] = lobby;
                    if (lobby.LobbyMembers.Length == 0)
                    {
                        StaticClasses.Lobbies.Remove(lobby.Id);
                    }
                    else if (lobby.LobbyOwnerId == playerId)
                    {
                        foreach (BoltFriend player in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(player.Id, out List<IEventSender> eventSenders))
                            {
                                eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyOwnerChanged", new object[] { lobby.LobbyOwnerId });
                            }
                        foreach (BoltFriend player in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(player.Id, out List<IEventSender> eventSenders))
                            {
                                eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyOwnerChanged", new object[] { lobby.LobbyOwnerId });
                            }
                        StaticClasses.Lobbies[lobby.Id].LobbyOwnerId = lobby.LobbyMembers.First().Id;
                    }
                    foreach (BoltFriend player in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out List<IEventSender> eventSenders))
                        eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onPlayerLeftLobby", new object[] { playerId });
                    foreach (BoltFriend player in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out List<IEventSender> eventSenders))
                        eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onPlayerLeftLobby", new object[] { playerId });
                }
                StaticClasses.Users.Remove(TcpClient);
                if (StaticClasses.EventSenders.ContainsKey(playerId))
                {
                    BoltMainDatabaseProvider.Instance.SetPlayerStatus(ObjectId.Parse(playerId), new PlayerStatus { onlineStatus = RpcServer.PlayerStatus.OnlineStatus.StateOffline, playInGame = null });
                    StaticClasses.PlayersStatus.Remove(playerId);
                    StaticClasses.EventSenders.Remove(playerId);
                }
            }
            /*User user = ServerService.Users.FirstOrDefault(u => u.Client == TcpClient);
			if (user != null)
			{
				try
				{
					messages.SaveTime(user.TimeInGame, user.Token);
				}
				catch (System.Exception)
				{
					Logger.Debug("Save Not Sucsseful");
				}
				finally
				{
					messages.setOflineStatus(TcpClient);
					//ServerService.Users.Remove(user);
				}
			}*/
        }
        private async Task<byte> ReceiveByteAsync()
        {
            byte[] array = new byte[1];
            if (await TcpClient.GetStream().ReadAsync(array, 0, 1) > 0)
            {
                return array[0];
            }
            throw new UserService.ReceiveException();
        }

        private async Task<int> ReceiveResponseSizeAsync()
        {
            Logger.Debug("Waiting response size");
            byte[] array = new byte[4];
            for (int i = 0; i < array.Length; i++)
            {
                array[array.Length - 1 - i] = await this.ReceiveByteAsync();
            }
            return BitConverter.ToInt32(array, 0);
        }
        public void ReceiveRequest(byte[] data)
        {
            RpcRequest response = RpcRequest.Parser.ParseFrom(data);
            if (Logger.LogDebug)
            {
                Logger.Debug("Request from client");
            }
            this._requestes.Enqueue(response);
        }
        public static byte[] WrapHeader(byte[] body)
        {
            byte[] bytes = BitConverter.GetBytes(body.Length);
            Array.Reverse(bytes);
            byte[] result;
            using (MemoryStream memoryStream = new MemoryStream(4 + body.Length))
            {
                memoryStream.Write(bytes, 0, bytes.Length);
                memoryStream.Write(body, 0, body.Length);
                result = memoryStream.ToArray();
            }
            return result;
        }
        private async Task SendResponce(ResponseMessage response)
        {
            byte[] array = response.ToByteArray();
            array = UserService.WrapHeader(array);
            if (Logger.LogDebug)
            {
                Logger.Debug("Write request " + array.Length + " bytes");
            }
            await this.TcpClient.GetStream().WriteAsync(array, 0, array.Length);
            if (Logger.LogDebug)
            {
                Logger.Debug(string.Concat(new string[]
                {
                    "Responce successfully send"
                }));
            }
        }
        public long RequestTimeout { get; set; } = 10000L;
        public void SendResponce(ResponseMessage request, CancellationToken ct = default(CancellationToken))
        {
            _reponses.Enqueue(request);
        }

        private async Task GetAndSendResponse(RpcRequest request)
        {
            try
            {
                if (GetClass.TryGetValue(request.ServiceName, out var handler2))
                {
                    await handler2.InvokeAsync(request);
                }
            }
            catch (System.Exception ex)
            {
                Logger.Exception(ex);
            }

        }

        public void ReceivePing()
        {
            if (!this._pingReceived && Logger.LogDebug)
            {
                Logger.Debug("Ping received successfully!");
            }
            this._pingReceived = true;
        }
        private void SendPong()
        {
            byte[] array = new byte[] {
                1
            };
            array = UserService.WrapHeader(array);
            this.TcpClient.GetStream().Write(array, 0, array.Length);
            if (Logger.LogDebug)
            {
                Logger.Debug("Pong sent successfully!");
            }
            _pongSignal = true;
        }

        private ConcurrentQueue<RpcRequest> _requestes;
        private ConcurrentQueue<ResponseMessage> _reponses;
        private bool _pingReceived = true;
        private class ReceiveException : SocketException
        {
        }
        public TcpClient TcpClient { get; private set; }
    }
}
