using Axlebolt.RpcSupport.Protobuf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Axlebolt.Bolt.Protobuf2;
using StandRiseServer.MongoDB.Game;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.MongoDB;
using MongoDB.Bson;

namespace StandRiseServer.RpcServer.Api
{
    public class MatchmakingRemoteService : RpcClass
    {
        public MatchmakingRemoteService(UserService user) : base(user) { }
        protected void SetLobbyMaxMembers(int maxMembers, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                var boltMain = BoltMainDatabaseProvider.Instance;
                // var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" &&
                    StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    lobby.MaxMembers = maxMembers;
                    foreach (BoltFriend player in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenderss))
                        {
                            eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null)
                                .SendEvent("onLobbyMaxMembersChanged", new object[] { (byte)maxMembers });
                        }

                    foreach (BoltFriend player in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenderss))
                        {
                            eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null)
                                .SendEvent("onLobbyMaxMembersChanged", new object[] { (byte)maxMembers });
                        }

                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    _user.SendResponce(new ResponseMessage
                    { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }
        protected void SetLobbyType(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                var from = new EnumFromByteMethod(typeof(Axlebolt.Bolt.Protobuf2.LobbyType));
                var type = (Axlebolt.Bolt.Protobuf2.LobbyType)from.FromBytes(values[0]);
                Logger.Debug($"SetLobbyType {type}");
                var boltMain = BoltMainDatabaseProvider.Instance;
                // var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    //lobby.Type = (BoltLobby.LobbyType)type;
                    StaticClasses.Lobbies[lobby.Id].Type = (BoltLobby.LobbyType)type;
                    foreach (BoltFriend player in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyTypeChanged", new object[] { type });
                        }
                    foreach (BoltFriend player in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyTypeChanged", new object[] { type });
                        }
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }

        protected void SetLobbyMaxSpectators(int maxMembers, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                var boltMain = BoltMainDatabaseProvider.Instance;
                //var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" &&
                    StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    lobby.MaxSpectators = maxMembers;
                    foreach (BoltFriend player in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenderss))
                        {
                            eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null)
                                .SendEvent("onLobbyMaxSpectatorsChanged", new object[] { (byte)maxMembers });
                        }

                    foreach (BoltFriend player in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenderss))
                        {
                            eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null)
                                .SendEvent("onLobbyMaxSpectatorsChanged", new object[] { (byte)maxMembers });
                        }

                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    _user.SendResponce(new ResponseMessage
                    { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }
        protected void CreateLobbyWithSpectators(string name, LobbyType lobbyType, int maxMembers, int maxSpectators, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                var boltMain = BoltMainDatabaseProvider.Instance;
                var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                var lobby = new BoltLobby(Guid.NewGuid().ToString(),
                    Id,
                    name,
                    EnumMapper<Axlebolt.Bolt.Protobuf2.LobbyType, BoltLobby.LobbyType>.ToOriginal(
                        (Axlebolt.Bolt.Protobuf2.LobbyType)lobbyType),
                    true, maxMembers,
                    maxSpectators,
                    new System.Collections.Concurrent.ConcurrentDictionary<string, string>(),
                    new List<BoltFriend> { playerDocument.GetBoltFriend() },
                    new List<BoltFriend>(), new List<BoltFriend>(),
                    new List<BoltFriend>(),
                    new GameServer() { Ip = "", Port = 5055 },
                    null)
                {
                    LobbyOwnerId = Id
                };
                var stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "")
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 401
                            }
                        }
                    });
                    return;
                }

                stat.playInGame.lobbyId = lobby.Id;
                BoltMainDatabaseProvider.Instance.SetPlayerStatus(ObjectId.Parse(Id), stat);
                StaticClasses.Lobbies.Add(lobby.Id, lobby);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    { Id = guid, Return = new ToByteMethod(typeof(Lobby)).ToBytes(lobby.ToOriginal(Id)) }
                });
                return;
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }
        protected void CreateLobby(string name, LobbyType lobbyType, int maxMembers, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                var boltMain = BoltMainDatabaseProvider.Instance;
                var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                var lobby = new BoltLobby(Guid.NewGuid().ToString(),
                    Id,
                    name,
                    EnumMapper<Axlebolt.Bolt.Protobuf2.LobbyType, BoltLobby.LobbyType>.ToOriginal(
                        (Axlebolt.Bolt.Protobuf2.LobbyType)lobbyType),
                    lobbyType == LobbyType.Public ? true : false, maxMembers,
                    0,
                    new System.Collections.Concurrent.ConcurrentDictionary<string, string>(),
                    new List<BoltFriend> { playerDocument.GetBoltFriend() },
                    new List<BoltFriend>(), new List<BoltFriend>(),
                    new List<BoltFriend>(),
                    new GameServer() { Ip = "", Port = 5055 },
                    null)
                {
                    LobbyOwnerId = Id
                };
                var stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "")
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 401
                            }
                        }
                    });
                    return;
                }

                stat.playInGame.lobbyId = lobby.Id;
                BoltMainDatabaseProvider.Instance.SetPlayerStatus(ObjectId.Parse(Id), stat);
                StaticClasses.Lobbies.Add(lobby.Id, lobby);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    { Id = guid, Return = new ToByteMethod(typeof(Lobby)).ToBytes(lobby.ToOriginal(Id)) }
                });
                return;
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }
        protected void SetLobbyData(Dictionary dictionary, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                //PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    Dictionary<string, string> dictionar = new Dictionary<string, string>(lobby.Data);
                    foreach (KeyValuePair<string, string> item in dictionary.Content)
                    {
                        if (string.IsNullOrEmpty(item.Value))
                        {
                            dictionar.Remove(item.Key);
                        }
                        else
                        {
                            dictionar[item.Key] = item.Value;
                        }
                    }
                    lobby.Data = dictionar;
                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    foreach (BoltFriend playerId in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyDataChanged", new object[] { dictionary });
                        }
                    foreach (BoltFriend playerId in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyDataChanged", new object[] { dictionary });
                        }
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }
        protected void SetLobbyOwner(string playerId, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                var boltMain = BoltMainDatabaseProvider.Instance;
                //var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                var stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" &&
                    StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out var lobby))
                {
                    lobby.AddLobbyMember(lobby.LobbyOwner);
                    lobby.LobbyOwnerId = playerId;
                    lobby.TryRemoveMember(playerId);
                    lobby.TryRemoveSpectator(playerId);
                    foreach (var player in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null)
                                .SendEvent("onLobbyOwnerChanged", new object[] { lobby.LobbyOwnerId });
                        }

                    foreach (var player in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null)
                                .SendEvent("onLobbyOwnerChanged", new object[] { lobby.LobbyOwnerId });
                        }

                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    _user.SendResponce(new ResponseMessage
                    { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });

        }
        protected void GetLobbyOwner(string lobbyId, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                if (StaticClasses.Lobbies.TryGetValue(lobbyId, out var lobby))
                {
                    var owner = lobby.LobbyOwner;
                    var protoOwner = FriendHelper.GetPlayer(owner.GetPlayerDocument());
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        { Id = guid, Return = new ToByteMethod(typeof(Axlebolt.Bolt.Protobuf2.Player)).ToBytes(protoOwner) }
                    });
                }
            }
        }
        protected void SetLobbyJoinable(bool joinable, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                //PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    lobby.Joinable = joinable;
                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    foreach (BoltFriend playerId in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyJoinableChanged", new object[] { joinable });
                        }
                    foreach (BoltFriend playerId in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyJoinableChanged", new object[] { joinable });
                        }
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }
        protected void SendLobbyChatMsg(string message, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                //Logger.Debug($"SendLobbyChatMsg {message} by {PlayerId}");
                var boltMain = BoltMainDatabaseProvider.Instance;
                //var playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    Async(() =>
                    {
                        foreach (BoltFriend player in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenders))
                            {
                                eventSenders[1].SendEvent("onLobbyChatMessage", new object[] { Id, message });
                            }
                        foreach (BoltFriend player in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(player.Id, out var eventSenders))
                            {
                                eventSenders[1].SendEvent("onLobbyChatMessage", new object[] { Id, message });
                            }
                    });
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
        }
        protected void LeaveLobby(string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                // PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    stat.playInGame.lobbyId = "";
                    BoltMainDatabaseProvider.Instance.SetPlayerStatus(ObjectId.Parse(Id), stat);
                    lobby.TryRemoveMember(Id);
                    lobby.TryRemoveSpectator(Id);
                    if (lobby.LobbyMembers.Length == 0)
                    {
                        StaticClasses.Lobbies.Remove(lobby.Id);
                        _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                        return;
                    }
                    if (lobby.LobbyOwnerId == Id)
                    {
                        lobby.LobbyOwnerId = lobby.LobbyMembers.First().Id;
                        foreach (BoltFriend playerId in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                            {
                                eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyOwnerChanged", new object[] { lobby.LobbyOwnerId });
                            }
                        foreach (BoltFriend playerId in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                            {
                                eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyOwnerChanged", new object[] { lobby.LobbyOwnerId });
                            }
                    }
                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    foreach (BoltFriend playerId in lobby.LobbyMembers)
                        if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onPlayerLeftLobby", new object[] { Id });
                        }
                    foreach (BoltFriend playerId in lobby.LobbySpectators)
                        if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onPlayerLeftLobby", new object[] { Id });
                        }
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }

        protected void InvitePlayerToLobby(string invitedPlayerId, Axlebolt.Bolt.Protobuf2.LobbyType playerType, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerDocument playerInvited = boltMain.GetPlayerDocument(ObjectId.Parse(invitedPlayerId));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    if (playerType == Axlebolt.Bolt.Protobuf2.LobbyType.FriendsOnly)
                    {
                        lobby.AddLobbyMemberInvite(playerInvited.GetBoltFriend());
                        foreach (BoltFriend playerId in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onNewPlayerInvitedToLobby", new object[] { Id, playerInvited.GetPlayerFriend(playerId.Id) });
                            }
                        foreach (BoltFriend playerId in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onNewPlayerInvitedToLobby", new object[] { Id, playerInvited.GetPlayerFriend(playerId.Id) });
                            }
                        if (StaticClasses.EventSenders.TryGetValue(invitedPlayerId, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onReceivedInviteToLobby", new object[] { playerDocument.GetPlayerFriend(invitedPlayerId), lobby.Id });
                        }
                    }
                    if (playerType == Axlebolt.Bolt.Protobuf2.LobbyType.Public)
                    {
                        lobby.AddLobbySpectatorInvite(playerInvited.GetBoltFriend());
                        foreach (BoltFriend playerId in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderse))
                            {
                                eventSenderse.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onNewSpectatorInvitedToLobby", new object[] { Id, playerInvited.GetPlayerFriend(playerId.Id) });
                            }
                        foreach (BoltFriend playerId in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderse))
                            {
                                eventSenderse.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onNewSpectatorInvitedToLobby", new object[] { Id, playerInvited.GetPlayerFriend(playerId.Id) });
                            }
                        if (StaticClasses.EventSenders.TryGetValue(invitedPlayerId, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onReceivedSpectatorInviteToLobby", new object[] { playerDocument.GetPlayerFriend(invitedPlayerId), lobby.Id });
                        }
                    }
                    StaticClasses.Lobbies[lobby.Id] = lobby;
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }

        protected void JoinLobby(string lobbyId, Axlebolt.Bolt.Protobuf2.LobbyType playerType, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (StaticClasses.Lobbies.TryGetValue(lobbyId, out BoltLobby lobby))
                {
                    if (lobby.Joinable)
                    {
                        if ((lobby.LobbyMembers.Length + 1) == lobby.MaxMembers)
                        {
                            _user.SendResponce(new ResponseMessage
                            {
                                RpcResponse = new RpcResponse
                                {
                                    Id = guid,
                                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                                    {
                                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                        Code = 5006
                                    }
                                }
                            });
                            return;
                        }
                        if (lobby.Type == BoltLobby.LobbyType.Public || (lobby.Type == BoltLobby.LobbyType.FriendsOnly && playerDocument.IsContainsFriend(lobby.LobbyOwnerId)) || (lobby.Type == BoltLobby.LobbyType.Private && lobby.IsMemberInvited(Id)))
                        {
                            lobby.RemoveLobbyAnyInvite(playerDocument.GetBoltFriend());
                            // if (playerType == Axlebolt.Bolt.Protobuf2.LobbyType.FriendsOnly)
                            //{
                            lobby.AddLobbyMember(playerDocument.GetBoltFriend());
                            foreach (BoltFriend playerId in lobby.LobbyMembers)
                                if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                                {
                                    eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onNewPlayerJoinedLobby", new object[] { playerDocument.GetPlayerFriend(playerId.Id) });
                                }
                            foreach (BoltFriend playerId in lobby.LobbySpectators)
                                if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                                {
                                    eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onNewPlayerJoinedLobby", new object[] { playerDocument.GetPlayerFriend(playerId.Id) });
                                }
                            /*}
                            else
                            {

                            }*/
                            StaticClasses.Lobbies[lobby.Id] = lobby;
                            stat.playInGame.lobbyId = lobby.Id;
                            BoltMainDatabaseProvider.Instance.SetPlayerStatus(ObjectId.Parse(Id), stat);
                            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(Lobby)).ToBytes(lobby.ToOriginal(Id)) } });
                            return;
                        }
                    }
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 5005
                            }
                        }
                    });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 5001
                    }
                }
            });
        }
        protected void RevokePlayerInvitationToLobby(string revokedPlayerId, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                //PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerDocument playerInvited = boltMain.GetPlayerDocument(ObjectId.Parse(revokedPlayerId));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    Async(() =>
                    {

                        lobby.RemoveLobbyAnyInvite(playerInvited.GetBoltFriend());
                        foreach (BoltFriend playerId in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onRevokeInviteToLobby", new object[] { Id, revokedPlayerId });
                            }
                        foreach (BoltFriend playerId in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onRevokeInviteToLobby", new object[] { Id, revokedPlayerId });
                            }
                        StaticClasses.Lobbies[lobby.Id] = lobby;
                    });
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }

        protected void SetLobbyPhotonGame(Axlebolt.Bolt.Protobuf2.PhotonGame photonGame, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                //PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    Async(() =>
                    {
                        foreach (BoltFriend playerId in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyPhotonGameChanged", new object[] { photonGame });
                            }
                        foreach (BoltFriend playerId in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onLobbyPhotonGameChanged", new object[] { photonGame });
                            }
                        StaticClasses.Lobbies[lobby.Id].PhotonGame = new RpcServer.PhotonGame { region = photonGame.Region, appVersion = photonGame.AppVersion, roomId = photonGame.RoomId };
                    });
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }

        protected void KickPlayerFromLobby(string kickedPlayerId, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                //PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                PlayerDocument kickedPlayer = boltMain.GetPlayerDocument(ObjectId.Parse(kickedPlayerId));
                PlayerStatus stat = StaticClasses.PlayersStatus[Id];
                if (stat.playInGame.lobbyId != "" && StaticClasses.Lobbies.TryGetValue(stat.playInGame.lobbyId, out BoltLobby lobby))
                {
                    Async(() =>
                    {
                        lobby.RemoveLobbyAny(kickedPlayer.GetBoltFriend());
                        foreach (BoltFriend playerId in lobby.LobbyMembers)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onPlayerKickedFromLobby", new object[] { Id, kickedPlayerId });
                            }
                        foreach (BoltFriend playerId in lobby.LobbySpectators)
                            if (StaticClasses.EventSenders.TryGetValue(playerId.Id, out List<IEventSender> eventSenderss))
                            {
                                eventSenderss.FirstOrDefault(a => a as MatchmakingEventSender != null).SendEvent("onPlayerKickedFromLobby", new object[] { Id, kickedPlayerId });
                            }
                        StaticClasses.Lobbies[lobby.Id] = lobby;
                    });
                    _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                    return;
                }
            }
            _user.SendResponce(new ResponseMessage
            {
                RpcResponse = new RpcResponse
                {
                    Id = guid,
                    Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                    {
                        Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                        Code = 401
                    }
                }
            });
        }

        public override void Invoke(RpcRequest request)
        {
            if (request.MethodName == "getInvitesToLobby") _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(LobbyInvite[])).ToBytes(new LobbyInvite[0]) } });
            else if (request.MethodName == "kickPlayerFromLobby") KickPlayerFromLobby((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "setLobbyPhotonGame") SetLobbyPhotonGame((Axlebolt.Bolt.Protobuf2.PhotonGame)new FromByteMethod(typeof(Axlebolt.Bolt.Protobuf2.PhotonGame)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "revokePlayerInvitationToLobby") RevokePlayerInvitationToLobby((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "joinLobbyAs") JoinLobby((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), (Axlebolt.Bolt.Protobuf2.LobbyType)new EnumFromByteMethod(typeof(Axlebolt.Bolt.Protobuf2.LobbyType)).FromBytes(request.Params[1]), request.Id);
            else if (request.MethodName == "invitePlayerToLobbyAs") InvitePlayerToLobby((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), (Axlebolt.Bolt.Protobuf2.LobbyType)new EnumFromByteMethod(typeof(Axlebolt.Bolt.Protobuf2.LobbyType)).FromBytes(request.Params[1]), request.Id);
            else if (request.MethodName == "leaveLobby") LeaveLobby(request.Id);
            else if (request.MethodName == "setLobbyJoinable") SetLobbyJoinable((bool)new FromByteMethod(typeof(bool)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "setLobbyData") SetLobbyData((Dictionary)new FromByteMethod(typeof(Dictionary)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "createLobby") CreateLobby((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), (LobbyType)new EnumFromByteMethod(typeof(LobbyType)).FromBytes(request.Params[1]), (int)new FromByteMethod(typeof(int)).FromBytes(request.Params[2]), request.Id);
            else if (request.MethodName == "createLobbyWithSpectators") CreateLobbyWithSpectators((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), (LobbyType)new EnumFromByteMethod(typeof(LobbyType)).FromBytes(request.Params[1]), (int)new FromByteMethod(typeof(int)).FromBytes(request.Params[2]), (int)new FromByteMethod(typeof(int)).FromBytes(request.Params[2]), request.Id);
            else if (request.MethodName == "setLobbyMaxMembers") SetLobbyMaxMembers((int)new FromByteMethod(typeof(int)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "setLobbyMaxSpectators") SetLobbyMaxSpectators((int)new FromByteMethod(typeof(int)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "setLobbyType") SetLobbyType(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "sendLobbyChatMsg") SendLobbyChatMsg((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), request.Id);
        }
    }
    public class MatchmakingEventSender : IEventSender
    {
        private UserService User { get; set; }
        public string eventListenerName { get; set; } = "MatchmakingRemoteEventListener";

        public MatchmakingEventSender(UserService user) { User = user; }
        protected void OnLobbyDataChanged(object[] param)
        {
            Dictionary dictionary = (Dictionary)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyDataChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(Dictionary)).ToBytes(dictionary));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyJoinableChanged(object[] param)
        {
            bool dictionary = (bool)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyJoinableChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(bool)).ToBytes(dictionary));
            User.SendResponce(responseMessage);
        }
        protected void OnNewPlayerJoinedLobby(object[] param)
        {
            PlayerFriend friend = (PlayerFriend)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onNewPlayerJoinedLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(friend));
            User.SendResponce(responseMessage);
        }
        protected void OnNewSpectatorJoinedLobby(object[] param)
        {
            PlayerFriend friend = (PlayerFriend)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onNewSpectatorJoinedLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(friend));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyPhotonGameChanged(object[] param)
        {
            Axlebolt.Bolt.Protobuf2.PhotonGame photonGame = (Axlebolt.Bolt.Protobuf2.PhotonGame)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyPhotonGameChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(Axlebolt.Bolt.Protobuf2.PhotonGame)).ToBytes(photonGame));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyChatMessage(object[] param)
        {
            string playerId = (string)param[0];
            string message = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyChatMessage", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(playerId));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(message));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyPlayerTypeChanged(object[] param)
        {
            string playerId = (string)param[0];
            Axlebolt.Bolt.Protobuf2.LobbyPlayerType type = (Axlebolt.Bolt.Protobuf2.LobbyPlayerType)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyPlayerTypeChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(playerId));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(Axlebolt.Bolt.Protobuf2.LobbyPlayerType)).ToBytes(type));
            User.SendResponce(responseMessage);
        }
        protected void OnNewPlayerInvitedToLobby(object[] param)
        {
            string senderId = (string)param[0];
            PlayerFriend friend = (PlayerFriend)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onNewPlayerInvitedToLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(senderId));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(friend));
            User.SendResponce(responseMessage);
        }
        protected void OnReceivedSpectatorInviteToLobby(object[] param)
        {
            PlayerFriend sender = (PlayerFriend)param[0];
            string lobbyId = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onReceivedSpectatorInviteToLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(sender));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(lobbyId));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyMaxSpectatorsChanged(object[] param)
        {
            byte value = (byte)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyMaxSpectatorsChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(byte)).ToBytes(value));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyTypeChanged(object[] param)
        {
            LobbyType type = (LobbyType)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyTypeChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(LobbyType)).ToBytes(type));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyNameChanged(object[] param)
        {
            string name = (string)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyNameChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(name));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyOwnerChanged(object[] param)
        {
            string newOwnerId = (string)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyOwnerChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(newOwnerId));
            User.SendResponce(responseMessage);
        }
        protected void OnPlayerKickedFromLobby(object[] param)
        {
            string kickInitiator = (string)param[0];
            string kickedPlayerId = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onPlayerKickedFromLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(kickInitiator));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(kickedPlayerId));
            User.SendResponce(responseMessage);
        }
        protected void OnNewSpectatorInvitedToLobby(object[] param)
        {
            string inviteInitiator = (string)param[0];
            PlayerFriend invitedPlayer = (PlayerFriend)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onNewSpectatorInvitedToLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(inviteInitiator));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(invitedPlayer));
            User.SendResponce(responseMessage);
        }
        protected void OnLobbyMaxMembersChanged(object[] param)
        {
            byte value = (byte)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onLobbyMaxMembersChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(byte)).ToBytes(value));
            User.SendResponce(responseMessage);
        }
        protected void OnReceivedInviteToLobby(object[] param)
        {
            PlayerFriend sender = (PlayerFriend)param[0];
            string lobbyId = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onReceivedInviteToLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(sender));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(lobbyId));
            User.SendResponce(responseMessage);
        }
        protected void OnPlayerLeftLobby(object[] param)
        {
            string leftPlayer = (string)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onPlayerLeftLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(leftPlayer));
            User.SendResponce(responseMessage);
        }
        protected void OnRevokeInviteToLobby(object[] param)
        {
            string kickInitiator = (string)param[0];
            string kickedPlayerId = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onRevokeInviteToLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(kickInitiator));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(kickedPlayerId));
            User.SendResponce(responseMessage);
        }
        protected void OnRefuseInviteToLobby(object[] param)
        {
            string kickInitiator = (string)param[0];
            string kickedPlayerId = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onRevokeInviteToLobby", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(kickInitiator));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(kickedPlayerId));
            User.SendResponce(responseMessage);
        }
        public void SendEvent(string eventName, object[] param)
        {
            if (eventName == "onLobbyDataChanged") OnLobbyDataChanged(param);
            else if (eventName == "onRefuseInviteToLobby") OnRefuseInviteToLobby(param);
            else if (eventName == "onRevokeInviteToLobby") OnRevokeInviteToLobby(param);
            else if (eventName == "onPlayerLeftLobby") OnPlayerLeftLobby(param);
            else if (eventName == "onReceivedInviteToLobby") OnReceivedInviteToLobby(param);
            else if (eventName == "onLobbyMaxMembersChanged") OnLobbyMaxMembersChanged(param);
            else if (eventName == "onNewSpectatorInvitedToLobby") OnNewSpectatorInvitedToLobby(param);
            else if (eventName == "onPlayerKickedFromLobby") OnPlayerKickedFromLobby(param);
            else if (eventName == "onLobbyOwnerChanged") OnLobbyOwnerChanged(param);
            else if (eventName == "onLobbyNameChanged") OnLobbyNameChanged(param);
            else if (eventName == "onLobbyTypeChanged") OnLobbyTypeChanged(param);
            else if (eventName == "onLobbyMaxSpectatorsChanged") OnLobbyMaxSpectatorsChanged(param);
            else if (eventName == "onReceivedSpectatorInviteToLobby") OnReceivedSpectatorInviteToLobby(param);
            else if (eventName == "onNewPlayerInvitedToLobby") OnNewPlayerInvitedToLobby(param);
            else if (eventName == "onLobbyPlayerTypeChanged") OnLobbyPlayerTypeChanged(param);
            else if (eventName == "onLobbyChatMessage") OnLobbyChatMessage(param);
            else if (eventName == "onLobbyPhotonGameChanged") OnLobbyPhotonGameChanged(param);
            else if (eventName == "onNewSpectatorJoinedLobby") OnNewSpectatorJoinedLobby(param);
            else if (eventName == "onNewPlayerJoinedLobby") OnNewPlayerJoinedLobby(param);
            else if (eventName == "onLobbyJoinableChanged") OnLobbyJoinableChanged(param); // 20 bylat
        }
    }
}
