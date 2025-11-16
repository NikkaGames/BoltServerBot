using Axlebolt.RpcSupport.Protobuf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Main;
using Google.Protobuf;
using Axlebolt.Bolt.Protobuf2;

namespace StandRiseServer.RpcServer.Api
{
    public class GameServerStatsRemoteService : RpcClass
    {
        public GameServerStatsRemoteService(UserService user) : base(user)
        {
        }

        protected void StoreStats(BinaryValue[] values, string guid)
        {
            if (StaticClasses.GameServerUsers.Contains(_user.TcpClient))
            {
                FromByteMethod from = new FromByteMethod(typeof(PlayerStats[]));
                PlayerStats[] storePlayerStats = (PlayerStats[])from.FromBytes(values[0]);
                BoltGameDatabaseProvider boltMain = BoltGameDatabaseProvider.Instance;
                if (storePlayerStats.Length > 0) foreach (PlayerStats storePlayerStat in storePlayerStats) boltMain.StoreStat(storePlayerStat);
                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }
        
        
        public override void Invoke(RpcRequest request)
        {
            if (request.MethodName == "storeStats") StoreStats(request.Params.ToArray(), request.Id);
            else _user.SendResponce(new ResponseMessage { RpcResponse = { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 404 } } });
        }
    }
}
