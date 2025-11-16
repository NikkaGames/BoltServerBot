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
    public class GameEventRemoteService : RpcClass
    {
        public GameEventRemoteService(UserService user) : base(user)
        {
        }

        protected void GetCurrentGameEvents(string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
                BoltMainDatabaseProvider boltMainatabaseProvider = BoltMainDatabaseProvider.Instance;
                GetCurrentGameEventsResponse currentGameEvents = new GetCurrentGameEventsResponse();
                BoltGameEventDocument boltGameEventDocument = boltGameDatabaseProvider.GetGameEvent("new_year_madness_2020");
                if (boltGameEventDocument.enabled)
                {
                    BoltPlayerGameEventDocument boltPlayerGameEventDocument = null;
                    try
                    {
                        boltPlayerGameEventDocument = boltMainatabaseProvider.GetGameEvent(ObjectId.Parse(Id));
                    }
                    catch (System.Exception)
                    {
                        boltMainatabaseProvider.CreatePlayerGameEvent(Id);
                        boltPlayerGameEventDocument = boltMainatabaseProvider.GetGameEvent(ObjectId.Parse(Id));
                    }
                    CurrentGameEvent gameEvent = new CurrentGameEvent { Id = boltGameEventDocument._id.ToString(), Code = boltGameEventDocument.code, CurrentDay = 0, DateSince = boltGameEventDocument.dateSince, DateUntil = boltGameEventDocument.dateUntil, DurationDays = boltGameEventDocument.durationDays, Points = boltPlayerGameEventDocument.points };
                    GamePass gamePass1 = new GamePass { Id = boltPlayerGameEventDocument._id.ToString(), Code = "FreePass", CurrentLevel = boltPlayerGameEventDocument.currentLevel, KeyItemDefinitionId = 0 };
                    GamePass gamePass2 = new GamePass { Id = boltPlayerGameEventDocument._id.ToString(), Code = "GoldPass", CurrentLevel = boltPlayerGameEventDocument.currentLevel, KeyItemDefinitionId = boltGameEventDocument.goldPassItem };
                    var gamePassesLevels = BoltGameEventDocument.GetByDocument(boltGameEventDocument.levels);
                    var freePassLevels = gamePassesLevels["freePass"].GetGamePassLevelsProto();
                    var goldPassLevels = gamePassesLevels["goldPass"].GetGamePassLevelsProto();
                    gamePass1.Levels.AddRange(freePassLevels);
                    gamePass2.Levels.AddRange(goldPassLevels);
                    gameEvent.GamePasses.Add(gamePass1);
                    gameEvent.GamePasses.Add(gamePass2);
                    currentGameEvents.GameEvents.Add(gameEvent);
                }
                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(GetCurrentGameEventsResponse)).ToBytes(currentGameEvents) } });
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }
        protected void GetCurrentChallenges(GetCurrentChallengesRequest request, string guid)
        {
            if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
            {
                BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
                GetCurrentChallengesResponse challengesResponse = new GetCurrentChallengesResponse();

                _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(GetCurrentChallengesResponse)).ToBytes(challengesResponse) } });
                return;
            }
            _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
        }

        public override void Invoke(RpcRequest request)
        {
            if (request.MethodName == "getCurrentGameEvents") GetCurrentGameEvents(request.Id);
            else if (request.MethodName == "getCurrentChallenges") GetCurrentChallenges((GetCurrentChallengesRequest)new FromByteMethod(typeof(GetCurrentChallengesRequest)).FromBytes(request.Params[0]), request.Id);

        }
    }
}