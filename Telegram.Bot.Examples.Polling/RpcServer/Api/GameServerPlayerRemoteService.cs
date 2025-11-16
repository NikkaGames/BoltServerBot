using Axlebolt.RpcSupport.Protobuf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Main;
using Google.Protobuf;
using MongoDB.Bson;

namespace StandRiseServer.RpcServer.Api
{
    public class GameServerPlayerRemoteService : RpcClass
    {
        public GameServerPlayerRemoteService(UserService user) : base(user)
        {
        }

        protected void SetPhotonGame(BinaryValue[] values, string guid)
        {
            if (StaticClasses.GameServerUsers.Contains(_user.TcpClient))
            {
                string Id = (string)new FromByteMethod(typeof(string)).FromBytes(values[0]);
                Axlebolt.Bolt.Protobuf2.PhotonGame photonGame = (Axlebolt.Bolt.Protobuf2.PhotonGame)new FromByteMethod(typeof(Axlebolt.Bolt.Protobuf2.PhotonGame)).FromBytes(values[1]);
                BoltMainDatabaseProvider boltMain = BoltMainDatabaseProvider.Instance;
                //PlayerDocument playerDocument = boltMain.GetPlayerDocument(ObjectId.Parse(Id));
                RpcServer.PlayerStatus playerStatus = StaticClasses.PlayersStatus[Id];
                if (playerStatus.playInGame != null && photonGame == null)
                    playerStatus.playInGame.photonGame = null;
                else if (playerStatus.playInGame != null)
                playerStatus.playInGame.photonGame = new PhotonGame { region = photonGame.Region, roomId = photonGame.RoomId, appVersion = photonGame.AppVersion };
                boltMain.SetPlayerStatus(ObjectId.Parse(Id), playerStatus);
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
            if (request.MethodName == "setPhotonGame") SetPhotonGame(request.Params.ToArray(), request.Id);
            else _user.SendResponce(new ResponseMessage { RpcResponse = { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 404 } } });
        }
    }
}
