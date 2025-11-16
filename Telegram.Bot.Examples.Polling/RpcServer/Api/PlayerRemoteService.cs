using Axlebolt.RpcSupport.Protobuf;
using MongoDB.Bson;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Game;
using StandRiseServer.MongoDB.Main;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StandRiseServer.RpcServer.Api
{
    public class PlayerRemoteService : RpcClass
    {
        public PlayerRemoteService(UserService user) : base(user)
        { }
        protected void SetPlayerAvatar(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                FromByteMethod from = new FromByteMethod(typeof(byte[]));
                byte[] Avatarforset = (byte[])from.FromBytes(values[0]);
                int[] rt = new int[Avatarforset.Length];
                rt = Avatarforset.Select(i => (int)i).ToArray();
                string avatarId = boltGame.FindOrCreateAvatar(rt);
                boltMain.SetPlayerAvatar(ObjectId.Parse(Id), avatarId);
                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse{ Id = guid, Return = new ToByteMethod(typeof(string)).ToBytes(avatarId) } });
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
        protected void GetCurrentPlayer(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new ToByteMethod(typeof(Axlebolt.Bolt.Protobuf2.Player)).ToBytes(new Axlebolt.Bolt.Protobuf2.Player
                        {
                            Id = playerDocument._id.ToString(),
                            Uid = playerDocument.uid,
                            Name = playerDocument.name,
                            AvatarId = playerDocument.avatarId,
                            TimeInGame = playerDocument.timeInGame,
                            RegistrationDate = playerDocument.createDate.MillisecondsSinceEpoch,
                            PlayerStatus = StaticClasses.PlayersStatus[Id].GetPlayerStatusProto()
                        })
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

        protected void SetPlayerName(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                FromByteMethod fromByte = new FromByteMethod(typeof(string));
                string name = (string)fromByte.FromBytes(values[0]);
                boltMain.SetPlayerName(ObjectId.Parse(Id), name);
                
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new BinaryValue
                        {
                            IsNull = true
                        }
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
        protected void SetAwayStatus(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                PlayerStatus status = StaticClasses.PlayersStatus[Id];
                status.onlineStatus = PlayerStatus.OnlineStatus.StateAway;
                boltMain.SetPlayerStatus(ObjectId.Parse(Id), status);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new BinaryValue
                        {
                            IsNull = true
                        }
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
        protected void SetOnlineStatus(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                PlayerStatus status = StaticClasses.PlayersStatus[Id];
                status.onlineStatus = PlayerStatus.OnlineStatus.StateOnline;
                boltMain.SetPlayerStatus(ObjectId.Parse(Id), status);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new BinaryValue
                        {
                            IsNull = true
                        }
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
        protected void BanMe(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                FromByteMethod fromByte1 = new FromByteMethod(typeof(string));
                FromByteMethod fromByte2 = new FromByteMethod(typeof(int));
                string banReason = (string)fromByte1.FromBytes(values[0]);
                int banCode = (int)fromByte2.FromBytes(values[1]);
                boltMain.BanPlayer(ObjectId.Parse(Id), banReason, banCode);
                _user.SendResponce(new ResponseMessage
                {
                    RpcResponse = new RpcResponse
                    {
                        Id = guid,
                        Return = new BinaryValue
                        {
                            IsNull = true
                        }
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
            if (request.MethodName == "setPlayerAvatar") SetPlayerAvatar(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "getPlayer") GetCurrentPlayer(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "setPlayerName") SetPlayerName(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "setAwayStatus") SetAwayStatus(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "setOnlineStatus") SetOnlineStatus(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "banMe") BanMe(request.Params.ToArray(), request.Id);
            else _user.SendResponce(new ResponseMessage { RpcResponse = { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 404 } } });
        }
    }
    public static class PlayerServiceHelper
    {
       /* public static PlayerStatus GetPlayerStatus(this BsonDocument bsonElements)
        {
            return PlayerStatus.GetByDocument(bsonElements);
        }*/
        public static Axlebolt.Bolt.Protobuf2.PlayerStatus GetPlayerStatusProto(this PlayerStatus bsonElements)
        {
            return PlayerStatus.GetByDocument(bsonElements);
        }
    }
}
