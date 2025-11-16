using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Google.Protobuf;
using Axlebolt.Bolt.Protobuf2;
using Axlebolt.RpcSupport.Protobuf;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Game;
using MongoDB.Bson;

namespace StandRiseServer.RpcServer.Api
{
    public class FriendsRemoteService : RpcClass
    {
        public FriendsRemoteService(UserService user) : base (user)
        {
        }

        public void getAvatars(BinaryValue[] value, string guid)
        {
            FromByteMethod from = new FromByteMethod(typeof(string[]));
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                string[] ids = (string[])from.FromBytes(value[0]);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new ToByteMethod(typeof(AvatarBinary[])).ToBytes(BoltGameDatabaseProvider.Instance.GetAvatars(ids))
                    }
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
        protected void GetPlayerFriendsIds(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                EnumFromByteMethod from = new EnumFromByteMethod(typeof(RelationshipStatus[]));
                RelationshipStatus[] ids = (RelationshipStatus[])from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                List<FriendDocument> sortedFriendsDocuments = new List<FriendDocument>();
                foreach (RelationshipStatus relationshipStatus in ids) sortedFriendsDocuments.AddRange(friendDocuments.Select(a => a.relationshipStatus.GetRelationshipStatus(a.playerInitiatorId == Id) == relationshipStatus ? a : null));
                if (sortedFriendsDocuments.Count() > 0)
                    sortedFriendsDocuments.RemoveAll(item => item == null);
                List<string> playerIds = sortedFriendsDocuments.Select(a => a.playerInitiatorId == Id ? a.playerId : a.playerInitiatorId).ToList();
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new ToByteMethod(typeof(string[])).ToBytes(playerIds.ToArray())
                    }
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
        protected void GetPlayerFriends(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                EnumFromByteMethod from = new EnumFromByteMethod(typeof(RelationshipStatus[]));
                RelationshipStatus[] ids = (RelationshipStatus[])from.FromBytes(values[0]);
                int page = (int)new FromByteMethod(typeof(int)).FromBytes(values[1]);
                int size = (int)new FromByteMethod(typeof(int)).FromBytes(values[2]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                List<FriendDocument> sortedFriendsDocuments = new List<FriendDocument>();
                foreach (RelationshipStatus relationshipStatus in ids) sortedFriendsDocuments.AddRange(friendDocuments.Select(a => a.relationshipStatus.GetRelationshipStatus(a.playerInitiatorId == Id) == relationshipStatus ? a : null));
                if (sortedFriendsDocuments.Count() > 0)
                    sortedFriendsDocuments.RemoveAll(item => item == null);
                List<PlayerFriend> playerFriends = sortedFriendsDocuments.Select(a => a.GetPlayerFriend(Id)).ToList();
                var result = playerFriends.Skip(page * size).Take(size);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new ToByteMethod(typeof(PlayerFriend[])).ToBytes(result.ToArray())
                    }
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
        protected void GetPlayerFriendById(string playerId, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                PlayerFriend friend = boltMain.GetPlayerDocument(ObjectId.Parse(playerId)).GetPlayerFriend(Id);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new ToByteMethod(typeof(PlayerFriend)).ToBytes(friend)
                    }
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
        protected void SendFriendRequest(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument == null)
                {
                    friendDocument = boltGame.CreatePlayerFriendDocument(new FriendDocument { playerId = friendId, playerInitiatorId = Id, relationshipStatus = RelationshipStatusCustom.Request });
                    if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders))
                    {
                        eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onNewFriendshipRequest", new object[] { friendDocument.GetPlayerFriend(friendDocument.playerInitiatorId) });
                    }
                }
                else
                {
                    if (friendDocument.playerInitiatorId != Id && friendDocument.relationshipStatus == RelationshipStatusCustom.Blocked)
                    {
                        _user.SendResponce(new ResponseMessage
                        {
                            RpcResponse = new RpcResponse
                            {
                                Id = guid,
                                Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                                {
                                    Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                    Code = 3102
                                }
                            }
                        });
                        return;
                    }
                    else
                    {
                        if (friendDocument.playerInitiatorId != Id)
                        {
                            friendDocument.playerInitiatorId = Id;
                            friendDocument.playerId = friendId;
                        }
                        friendDocument.relationshipStatus = RelationshipStatusCustom.Request;
                        boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                        if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders))
                        {
                            eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onFriendAdded", new object[] { friendDocument.GetPlayerFriend(friendDocument.playerInitiatorId) });
                        }
                    }
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(RelationshipStatus.RequestRecipient)
                    }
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
        protected void AcceptFriendRequest(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument == null)
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 500
                            }
                        }
                    });
                    return;
                }
                else
                {
                    if (friendDocument.relationshipStatus == RelationshipStatusCustom.None)
                    {
                        _user.SendResponce(new ResponseMessage
                        {
                            RpcResponse = new RpcResponse
                            {
                                Id = guid,
                                Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                                {
                                    Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                    Code = 500
                                }
                            }
                        });
                        return;
                    }
                    friendDocument.relationshipStatus = RelationshipStatusCustom.Friend;
                    boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                    if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders))
                    {
                        eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onFriendAdded", new object[] { friendDocument.GetPlayerFriend(friendDocument.playerInitiatorId) });
                    }
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(RelationshipStatus.Friend)
                    }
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
        protected void IgnoreFriendRequest(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument == null)
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 500
                            }
                        }
                    });
                    return;
                }
                else
                {
                    if (friendDocument.playerInitiatorId == Id)
                    {
                        _user.SendResponce(new ResponseMessage
                        {
                            RpcResponse = new RpcResponse
                            {
                                Id = guid,
                                Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                                {
                                    Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                    Code = 500
                                }
                            }
                        });
                        return;
                    }
                    friendDocument.relationshipStatus = RelationshipStatusCustom.Ignored;
                    boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(friendDocument.relationshipStatus.GetRelationshipStatus(friendDocument.playerInitiatorId == Id))
                    }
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
        protected void RevokeFriendRequest(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument == null)
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 500
                            }
                        }
                    });
                    return;
                }
                else
                {
                    if (friendDocument.playerId == Id)
                    {
                        _user.SendResponce(new ResponseMessage
                        {
                            RpcResponse = new RpcResponse
                            {
                                Id = guid,
                                Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                                {
                                    Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                    Code = 500
                                }
                            }
                        });
                        return;
                    }
                    friendDocument.relationshipStatus = RelationshipStatusCustom.None;
                    boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                    if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders))
                    {
                        eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onRevokeFriendshipRequest", new object[] { friendDocument.GetPlayerFriend(friendDocument.playerInitiatorId) });
                    }
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(RelationshipStatus.None)
                    }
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
        protected void UnblockFriend(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument == null)
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 500
                            }
                        }
                    });
                    return;
                }
                else
                {
                    if (friendDocument.playerId == Id)
                    {
                        _user.SendResponce(new ResponseMessage
                        {
                            RpcResponse = new RpcResponse
                            {
                                Id = guid,
                                Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                                {
                                    Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                    Code = 500
                                }
                            }
                        });
                        return;
                    }
                    friendDocument.relationshipStatus = RelationshipStatusCustom.None;
                    boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(friendDocument.relationshipStatus.GetRelationshipStatus(friendDocument.playerInitiatorId == Id))
                    }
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
        protected void RemoveFriend(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument.playerId == friendId)
                {
                    string play = friendDocument.playerId;
                    string initiatior = friendDocument.playerInitiatorId;
                    friendDocument.playerId = initiatior;
                    friendDocument.playerInitiatorId = play;
                }
                friendDocument.relationshipStatus = RelationshipStatusCustom.Ignored;
                boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders))
                {
                    eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onFriendRemoved", new object[] { Id });
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(RelationshipStatus.Ignored)
                    }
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
        protected void BlockFriend(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(string));
                string friendId = (string)from.FromBytes(values[0]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                FriendDocument friendDocument = friendDocuments.FirstOrDefault(a => a.playerId == friendId || a.playerInitiatorId == friendId);
                if (friendDocument == null)
                    friendDocument = boltGame.CreatePlayerFriendDocument(new FriendDocument { playerId = friendId, playerInitiatorId = Id, relationshipStatus = RelationshipStatusCustom.Blocked });
                else
                {
                    if (friendDocument.playerInitiatorId == friendId)
                    {
                        string play = friendDocument.playerId;
                        string initiatior = friendDocument.playerInitiatorId;
                        friendDocument.playerId = initiatior;
                        friendDocument.playerInitiatorId = play;
                    }
                    friendDocument.relationshipStatus = RelationshipStatusCustom.Blocked;
                    boltGame.UpdatePlayerFriendDocument(Id, friendId, friendDocument);
                    if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders))
                    {
                        eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onFriendRemoved", new object[] { Id });
                    }
                }
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new EnumToByteMethod(typeof(RelationshipStatus)).ToBytes(RelationshipStatus.Blocked)
                    }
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
        protected void SearchPlayers(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                string value = (string)new FromByteMethod(typeof(string)).FromBytes(values[0]);
                int page = (int)new FromByteMethod(typeof(int)).FromBytes(values[1]);
                int size = (int)new FromByteMethod(typeof(int)).FromBytes(values[2]);
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(Id);
                PlayerFriend[] playerDocuments = boltMain.GetPlayersDocumentsByUid(value).Select(a => { FriendDocument friend = friendDocuments.FirstOrDefault(b => b.playerId == a._id.ToString() || b.playerInitiatorId == a._id.ToString()); if (friend != null) return friend.GetPlayerFriend(Id); return a.GetPlayerFriend(); }).ToArray();
                var result = playerDocuments.Skip(page * size).Take(size);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new ToByteMethod(typeof(PlayerFriend[])).ToBytes(result.ToArray())
                    }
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
        public override void Invoke(RpcRequest request)
        {
            if (request.MethodName == "getAvatars") getAvatars(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "getPlayerFriendsIds") GetPlayerFriendsIds(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "getPlayerFriends") GetPlayerFriends(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "getPlayerFriendById") GetPlayerFriendById((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), request.Id);
            else if (request.MethodName == "searchPlayers") SearchPlayers(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "blockFriend") BlockFriend(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "removeFriend") RemoveFriend(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "unblockFriend") UnblockFriend(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "revokeFriendRequest") RevokeFriendRequest(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "ignoreFriendRequest") IgnoreFriendRequest(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "acceptFriendRequest") AcceptFriendRequest(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "sendFriendRequest") SendFriendRequest(request.Params.ToArray(), request.Id);
        }
    }
    public class FriendsRemoteEventSender : IEventSender
    {
        private UserService User { get; set; }
        public string eventListenerName { get; set; } = "FriendsRemoteEventListener";

        public FriendsRemoteEventSender(UserService user) { User = user; }
        protected void OnFriendRemoved(object[] param)
        {
            string playerId = (string)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onFriendRemoved", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(playerId));
            User.SendResponce(responseMessage);
        }
        protected void OnFriendAdded(object[] param)
        {
            PlayerFriend player = (PlayerFriend)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onFriendAdded", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(player));
            User.SendResponce(responseMessage);
        }
        protected void OnFriendAvatarChanged(object[] param)
        {
            string playerId = (string)param[0];
            string avatarId = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onFriendAvatarChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(playerId));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(avatarId));
            User.SendResponce(responseMessage);
        }

        protected void OnPlayerStatusChanged(object[] param)
        {
            string playerId = (string)param[0];
            Axlebolt.Bolt.Protobuf2.PlayerStatus playerStatus = (Axlebolt.Bolt.Protobuf2.PlayerStatus)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onPlayerStatusChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(playerId));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(Axlebolt.Bolt.Protobuf2.PlayerStatus)).ToBytes(playerStatus));
            User.SendResponce(responseMessage);
        }
        protected void OnNewFriendshipRequest(object[] param)
        {
            PlayerFriend player = (PlayerFriend)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onNewFriendshipRequest", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(player));
            User.SendResponce(responseMessage);
        }
        protected void OnRevokeFriendshipRequest(object[] param)
        {
            PlayerFriend player = (PlayerFriend)param[0];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onRevokeFriendshipRequest", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(PlayerFriend)).ToBytes(player));
            User.SendResponce(responseMessage);
        }
        protected void OnFriendNameChanged(object[] param)
        {
            string playerId = (string)param[0];
            string newName = (string)param[1];
            ResponseMessage responseMessage = new ResponseMessage { EventResponse = new EventResponse { EventName = "onFriendNameChanged", ListenerName = eventListenerName } };
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(playerId));
            responseMessage.EventResponse.Params.Add(ProtoReflectionUtils.CreateToByteMethod(typeof(string)).ToBytes(newName));
            User.SendResponce(responseMessage);
        }
        public void SendEvent(string eventName, object[] param)
        {
            if (eventName == "onFriendNameChanged") OnFriendNameChanged(param);
            else if (eventName == "onRevokeFriendshipRequest") OnRevokeFriendshipRequest(param);
            else if (eventName == "onNewFriendshipRequest") OnNewFriendshipRequest(param);
            else if (eventName == "onPlayerStatusChanged") OnPlayerStatusChanged(param);
            else if (eventName == "onFriendAvatarChanged") OnFriendAvatarChanged(param);
            else if (eventName == "onFriendAdded") OnFriendAdded(param);
            else if (eventName == "onFriendRemoved") OnFriendRemoved(param);
        }
    }
}
