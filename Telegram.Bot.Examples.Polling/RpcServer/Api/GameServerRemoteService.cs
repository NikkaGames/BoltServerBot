using Axlebolt.RpcSupport.Protobuf;
using Axlebolt.Bolt.Protobuf2;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Main;
using Google.Protobuf;

namespace StandRiseServer.RpcServer.Api
{
    public class GameServerRemoteService : RpcClass
    {
        public GameServerRemoteService(UserService user) : base(user)
        {
        }

        protected void ServerHandshake(BinaryValue[] values, string guid)
        {
            FromByteMethod from = new FromByteMethod(typeof(ServerHandshake));
            ResponseMessage result = null;
            ServerHandshake serverHandshake = (ServerHandshake)from.FromBytes(values[0]);
            BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
            GameDocument game = boltMain.GetGameInfo();
            if (game.code.Contains(serverHandshake.ApiKey))
            {
                if (StaticClasses.GameServerUsers.Contains(_user.TcpClient))
                {
                    _user.SendResponce(new ResponseMessage
                    {
                        RpcResponse = new RpcResponse
                        {
                            Id = guid,
                            Exception = new Axlebolt.RpcSupport.Protobuf.Exception
                            {
                                Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8),
                                Code = 1332
                            }
                        }
                    });
                    return;
                }
                StaticClasses.GameServerUsers.Add(_user.TcpClient);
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
            }
            
        }
        protected void Logout(BinaryValue[] values, string guid)
        {
            if (StaticClasses.GameServerUsers.Contains(_user.TcpClient))
            {
                StaticClasses.GameServerUsers.Remove(_user.TcpClient);
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }
        public override void Invoke(RpcRequest request)
        {
            if (request.MethodName == "serverHandshake") ServerHandshake(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "logout") Logout(request.Params.ToArray(), request.Id);
            else _user.SendResponce(new ResponseMessage { RpcResponse = { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 404 } } });
        }
    }
}
