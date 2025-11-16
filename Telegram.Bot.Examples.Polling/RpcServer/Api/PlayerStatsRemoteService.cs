using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Axlebolt.Bolt.Protobuf2;
using Axlebolt.RpcSupport.Protobuf;
using MongoDB.Bson;
using StandRiseServer.MongoDB;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.MongoDB.Main.PlayerStats;

namespace StandRiseServer.RpcServer.Api
{

    public class PlayerStatsRemoteService : RpcClass
    {
        public PlayerStatsRemoteService(UserService user) : base(user) { }

        private static List<BsonElement> Expect(List<BsonElement> fromt, List<BsonElement> to)
        {
            List<BsonElement> result = new List<BsonElement>();
            List<string> list1 = new List<string>();
            List<string> list2 = new List<string>();
            foreach (BsonElement bsonElement in fromt)
            {
                list1.Add(bsonElement.Name);
            }
            foreach (BsonElement bsonElement in to)
            {
                list2.Add(bsonElement.Name);
            }
            List<string> expected = list1.Except(list2).ToList();
            if (expected.Count > 0)
                foreach (BsonElement bsonElement in fromt)
                {
                    foreach (string str in expected)
                    {
                        if (bsonElement.Name == str)
                            result.Add(bsonElement);
                    }
                }
            return result;
        }
        protected void GetPlayerStats(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                FromByteMethod from = new FromByteMethod(typeof(string));
                string playerId = (string)from.FromBytes(values[0]);
                BoltGameDatabaseProvider boltMain = BoltGameDatabaseProvider.Instance;
                PlayerStatsDocument playerStatsDocument = boltMain.GetPlayerStatsDocument(playerId);
                Stats stats = new Stats();
                PlayerStat[] playerStats = playerStatsDocument.stats.Select((a) => a.GetPlayerStat()).ToArray();
                stats.Stat.AddRange(playerStats);
                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(Stats)).ToBytes(stats) } });
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }

        protected void GetStats(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltMain = BoltGameDatabaseProvider.Instance;
                PlayerStatsDocument playerStatsDocument = null;
                try 
                {
                    playerStatsDocument = boltMain.GetPlayerStatsDocument(Id);
                } catch (System.Exception)
                {
                    boltMain.CreatePlayerStats(Id);
                    playerStatsDocument = boltMain.GetPlayerStatsDocument(Id);
                }
                List<BsonElement> nullStats = MongoDB.Main.PlayerStatsExtension.GetAllNullStats();
                List<BsonElement> playerStatsOrig = playerStatsDocument.stats.ToList();
                List<BsonElement> expected = Expect(nullStats, playerStatsOrig);
                if (expected.Count > 0)
                {
                    foreach (BsonElement bsonElement in expected)
                    {
                        playerStatsOrig.Add(bsonElement);
                        boltMain.StoreStat(ObjectId.Parse(Id), bsonElement.Name, bsonElement.Value.AsInt32);
                    }
                }
                Stats stats = new Stats();
                stats.Stat.AddRange(playerStatsOrig.Select((a) => a.GetPlayerStat()).ToArray());
                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(Stats)).ToBytes(stats) } });
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }

        protected void StoreStats(BinaryValue[] values, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                FromByteMethod from = new FromByteMethod(typeof(StorePlayerStat[]));
                StorePlayerStat[] storePlayerStats = (StorePlayerStat[])from.FromBytes(values[0]);
                BoltGameDatabaseProvider boltMain = BoltGameDatabaseProvider.Instance;
                if (storePlayerStats.Length > 0) foreach (StorePlayerStat storePlayerStat in storePlayerStats) boltMain.StoreStat(ObjectId.Parse(Id), storePlayerStat);
                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new BinaryValue { IsNull = true } } });
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }

        public override void Invoke(RpcRequest request)
        {
            if (request.MethodName == "getPlayerStats") GetPlayerStats(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "getStats") GetStats(request.Params.ToArray(), request.Id);
            else if (request.MethodName == "storeStats") StoreStats(request.Params.ToArray(), request.Id);
            else _user.SendResponce(new ResponseMessage { RpcResponse = { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 404 } } });
        }
    }
}
