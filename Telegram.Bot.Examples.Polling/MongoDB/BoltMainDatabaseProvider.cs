using MongoDB.Bson;
using MongoDB.Driver;
using StandRiseServer.MongoDB.Data;
using StandRiseServer.MongoDB.Game;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.RpcServer;
using StandRiseServer.RpcServer.Api;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace StandRiseServer.MongoDB
{
    public class BoltMainDatabaseProvider : BoltDatabaseProviderBase
    {
        public override BoltDatabaseType DatabaseType => BoltDatabaseType.Main;

        private const string BoltDatabaseName = "StandRise";

        public static BoltMainDatabaseProvider Instance { get; set; }
        protected override Task FilterDatabaseNames(List<string> databaseNames)
        {
            if (databaseNames == null)
                return base.FilterDatabaseNames(null);

            databaseNames.RemoveAll(s => s != "bolt");
            return base.FilterDatabaseNames(databaseNames);
        }

        public string FindObjectId(string uid)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var _collection = database.GetCollection<PlayerStruct>("player");
            var filterBuilder = new FilterDefinitionBuilder<PlayerStruct>();
            var filter = filterBuilder.Eq("uid", uid);
            var resultxd = _collection.Find(filter).FirstOrDefault();
            return resultxd._id.ToString();
        }

        protected override Task FilterCollectionNames(string databaseName, List<string> collectionNames)
        {
            if (collectionNames == null)
                return base.FilterCollectionNames(databaseName, null);

            collectionNames.RemoveAll(s => s.StartsWith("system."));

            return base.FilterCollectionNames(databaseName, collectionNames);
        }

        #region Actions
        #region EditGameInfo

        public GameDocument GetGameInfo()
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<GameDocument>("game");
            return collection.Find(new FilterDefinitionBuilder<GameDocument>().Empty).First();
        }

        public Task<GameDocument> GetGameInfoAsync()
        {
            return Async(GetGameInfo);
        }

        public Task<GameDocument> GetGameInfoAsync(string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(GetGameInfo, processName, processDescription, parentProcessId);
        }

        public void SetGameInfo(GameDocument gameDocument, int originalId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<GameDocument>("game");
            var filter = new FilterDefinitionBuilder<GameDocument>().Eq("_id", originalId);
            var result = collection.ReplaceOne(filter, gameDocument);
            Logger.Debug(result);
        }

        public Task SetGameInfoAsync(GameDocument gameDocument, int originalId)
        {
            return Async(() => SetGameInfo(gameDocument, originalId));
        }

        public Task SetGameInfoAsync(GameDocument gameDocument, int originalId, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => SetGameInfo(gameDocument, originalId), processName, processDescription, parentProcessId);
        }

        #endregion

        #region Accounts

        public HashDocument GetHashDocument(string version, string gameId)
        {
            const string collectionName = "hashes";

            var database = _client.GetDatabase(BoltDatabaseName);
            var hashesCollection = database.GetCollection<HashDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<HashDocument>().Eq("version", version) & new FilterDefinitionBuilder<HashDocument>().Eq("gameId", gameId);
            var tet = hashesCollection.Find(filter);
            if (tet.CountDocuments() == 0)
                throw new HashDocumentNotFoundException();
            return tet.First();
        }

        public DevicesInfoDocument GetDeviceInfoDocument(string DeviceId)
        {
            const string collectionName = "deviceinfo";

            var database = _client.GetDatabase(BoltDatabaseName);
            var hashesCollection = database.GetCollection<DevicesInfoDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<DevicesInfoDocument>().Eq("DeviceId", DeviceId);
            var tet = hashesCollection.Find(filter);
            if (tet.CountDocuments() == 0)
                throw new DeviceInfoNotFoundException();
            return tet.First();
        }
        public void SetPlayerAvatar(ObjectId objectId, string avatarId)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", objectId);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("avatarId", avatarId);

            playersCollection.UpdateOne(filter, update);
            Async(() => {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
                List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(objectId.ToString());
                string[] friendsIds = friendDocuments.Select(a => a.playerInitiatorId == objectId.ToString() ? a.playerId : a.playerInitiatorId).ToArray();
                foreach (string friendId in friendsIds) if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders)) eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onFriendAvatarChanged", new object[] { objectId.ToString(), avatarId  });
                });
        }

        public void AddPlayerTime(ObjectId objectId, int minutes)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id",objectId);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Inc("timeInGame", minutes);
            playersCollection.UpdateOne(filter, update);
        }
        public void SetPlayerName(ObjectId objectId, string name)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", objectId);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("name", name);

            playersCollection.UpdateOne(filter, update);
            Async(() => {
                BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
            List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(objectId.ToString());
            string[] friendsIds = friendDocuments.Select(a => a.playerInitiatorId == objectId.ToString() ? a.playerId : a.playerInitiatorId).ToArray();
            foreach (string friendId in friendsIds) if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders)) eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onFriendNameChanged", new object[] { objectId.ToString(), name });
            });
        }

        public void BanPlayer(ObjectId playerId, string banReason, int banCode)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", playerId);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("isBanned", true);
            update.AddToSet("banReason", banReason);
            update.AddToSet("banCode", banCode);

            playersCollection.UpdateOne(filter, update);

            var accountGoogle = GetGoogleAccountByPlayerId(playerId.ToString());
            var deviceId = accountGoogle.deviceInfo["deviceId"].AsString;
            const string collectionName2 = "deviceinfo";
            var hashesCollection = database.GetCollection<DevicesInfoDocument>(collectionName2);
            var filter2 = new FilterDefinitionBuilder<DevicesInfoDocument>().Eq("DeviceId", deviceId);
            var update2 = new UpdateDefinitionBuilder<DevicesInfoDocument>().Set("isBanned", true);

            hashesCollection.UpdateOne(filter2, update2);
        }

        public void BanPlayer(string playerId, string banReason, int banCode)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", ObjectId.Parse(playerId));
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("isBanned", true);
            var update2 = new UpdateDefinitionBuilder<PlayerDocument>().Set("banReason", banReason);
            var update3 = new UpdateDefinitionBuilder<PlayerDocument>().Set("banCode", banCode);

            playersCollection.UpdateOne(filter, update);
            playersCollection.UpdateOne(filter, update2);
            playersCollection.UpdateOne(filter, update3);
        }

        public void ChangeId(string playerId, string newId)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", ObjectId.Parse(playerId));
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("uid", newId);

            playersCollection.UpdateOne(filter, update);
        }

        public void ServerM(string new_server)
        {
            const string collectionName = "game";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", 1);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("androidSettings.regions", new_server);

            playersCollection.UpdateOne(filter, update);
        }

        public void HashM(string version, string hash)
        {
            const string collectionName = "hashes";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("version", version);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("hash", hash);

            playersCollection.UpdateOne(filter, update);
        }

        public void SignM(string version, string signature)
        {
            const string collectionName = "hashes";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("version", version);
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("signature", signature);

            playersCollection.UpdateOne(filter, update);
        }

        public void UnbanPlayer(string playerId)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", ObjectId.Parse(playerId));
            var update = new UpdateDefinitionBuilder<PlayerDocument>().Set("isBanned", false);
            var update2 = new UpdateDefinitionBuilder<PlayerDocument>().Set("banReason", "");
            var update3 = new UpdateDefinitionBuilder<PlayerDocument>().Set("banCode", "");

            playersCollection.UpdateOne(filter, update);
            playersCollection.UpdateOne(filter, update2);
            playersCollection.UpdateOne(filter, update3);
        }

        public void SetPlayerStatus(ObjectId playerId, PlayerStatus playerStatus)
        {
            if (StaticClasses.PlayersStatus.ContainsKey(playerId.ToString()))
            {
                StaticClasses.PlayersStatus[playerId.ToString()] = playerStatus;
            }
            else
            {
                StaticClasses.PlayersStatus.Add(playerId.ToString(), playerStatus);
            }
            Async(() => {
            BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
            List<FriendDocument> friendDocuments = boltGame.GetPlayerFriends(playerId.ToString());
            string[] friendsIds = friendDocuments.Select(a => a.playerInitiatorId == playerId.ToString() ? a.playerId : a.playerInitiatorId).ToArray();
            foreach (string friendId in friendsIds) if (StaticClasses.EventSenders.TryGetValue(friendId, out List<IEventSender> eventSenders)) eventSenders.FirstOrDefault(a => a as FriendsRemoteEventSender != null).SendEvent("onPlayerStatusChanged", new object[] { playerId.ToString(), playerStatus.GetPlayerStatusProto() });
            });
        }

        public int GetLastId()
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            return Convert.ToInt32(playersCollection.Find(new BsonDocument()).Sort(new BsonDocument("_id", -1)).First().uid);
        }
        public PlayerDocument GetPlayerDocument(ObjectId Id)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("_id", Id);
            return playersCollection.Find(filter).First();
        }
        public static string StripHTML(string input)
        {
            return Regex.Replace(input, "<.*?>", String.Empty);
        }
        public PlayerDocument[] GetPlayersDocumentsByUid(string uid)
        {
            const string collectionName = "player";
            string value = StripHTML(uid);
            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            //var filter = new BsonDocument { { "uid", new BsonDocument { { "$regex", value }, { "$options", "i" } } } };//new FilterDefinitionBuilder<PlayerDocument>().Matches("uid", value);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("uid", uid);
            return playersCollection.Find(filter).ToList().ToArray();
        }
        public ObjectId CreatePlayer(string playerName, string playerUid)
        {
            const string collectionName = "player";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
            {
                new BsonElement("name", playerName),
                new BsonElement("uid", playerUid),
                new BsonElement("avatarId", ""),
                new BsonElement("timeInGame", 0),
                new BsonElement("noDetectRoot", false),
                new BsonElement("isBanned", false),
                new BsonElement("banCode", ""),
                new BsonElement("banReason", ""),
                new BsonElement("updateDate", (BsonDateTime)DateTime.Now),
                new BsonElement("createDate", (BsonDateTime)DateTime.Now)
            } as IEnumerable<BsonElement>));

            var playersCollection = database.GetCollection<PlayerDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerDocument>().Eq("uid", playerUid);
            var createdPlayer = playersCollection.Find(filter).First();
            return createdPlayer._id;
        }
        public void UpdateAccountDeviceInfo(string googleId, DeviceInfo deviceInfo)
        {
            const string collectionName = "account_google";

            var database = _client.GetDatabase(BoltDatabaseName);
            var accountsCollection = database.GetCollection<GoogleAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<GoogleAccountDocument>().Eq("googleId", googleId);
            var update = new UpdateDefinitionBuilder<GoogleAccountDocument>().Set("deviceInfo", deviceInfo.GetBsonElements());

            accountsCollection.UpdateOne(filter, update);
        }
        public void UpdateAccountVerificationInfo(string googleId, Verification verification)
        {
            const string collectionName = "account_google";

            var database = _client.GetDatabase(BoltDatabaseName);
            var accountsCollection = database.GetCollection<GoogleAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<GoogleAccountDocument>().Eq("googleId", googleId);
            var update = new UpdateDefinitionBuilder<GoogleAccountDocument>().Set("verification", verification.GetBsonElements());

            accountsCollection.UpdateOne(filter, update);
        }
        public DevicesInfoDocument CreateDeviceInfo(DeviceInfo deviceInfo)
        {
            const string collectionName = "deviceinfo";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<DevicesInfoDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<DevicesInfoDocument>().Eq("DeviceId", deviceInfo.DeviceId);
            var hwid = playersCollection.Find(filter);
            if (hwid.CountDocuments() == 0)
            {
                var collection = database.GetCollection<BsonDocument>(collectionName);
                collection.InsertOne(new BsonDocument(new BsonElement[]
                {
                new BsonElement("DeviceId", deviceInfo.DeviceId),
                new BsonElement("DeviceModel", deviceInfo.DeviceModel),
                new BsonElement("isBanned", false)
                } as IEnumerable<BsonElement>));
            }
            var createdHwid = playersCollection.Find(filter).First();
            return createdHwid;
        }

        public Task<ObjectId> CreatePlayerAsync(string playerName, string playerUid)
        {
            return Async(() => CreatePlayer(playerName, playerUid));
        }

        public void SetPlayerForGoogleAccount(ObjectId accountId, string playerId)
        {
            const string collectionName = "account_google";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<GoogleAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<GoogleAccountDocument>().Eq("_id", accountId);
            var update = new UpdateDefinitionBuilder<GoogleAccountDocument>().Set("playerId", playerId);

            collection.UpdateOne(filter, update);
        }
        public GoogleAccountDocument GetGoogleAccountByPlayerId(string playerId)
        {
            const string collectionName = "account_google";

            var database = _client.GetDatabase(BoltDatabaseName);
            var accountsCollection = database.GetCollection<GoogleAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<GoogleAccountDocument>().Eq("playerId", playerId);
            var createdAccount = accountsCollection.Find(filter);
            if (createdAccount.CountDocuments() == 0)
                throw new AccountNotFoundException();
            return createdAccount.First();
        }
        public GoogleAccountDocument GetGoogleAccount(string googleId)
        {
            const string collectionName = "account_google";

            var database = _client.GetDatabase(BoltDatabaseName);
            var accountsCollection = database.GetCollection<GoogleAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<GoogleAccountDocument>().Eq("googleId", googleId);
            var createdAccount = accountsCollection.Find(filter);
            if (createdAccount.CountDocuments() == 0)
                throw new AccountNotFoundException();
            return createdAccount.First();
        }
        public TestAccountDocument GetTestAccount(string token)
        {
            const string collectionName = "account_test";

            var database = _client.GetDatabase(BoltDatabaseName);
            var accountsCollection = database.GetCollection<TestAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<TestAccountDocument>().Eq("token", token);
            var createdAccount = accountsCollection.Find(filter);
            if (createdAccount.CountDocuments() == 0)
                throw new AccountNotFoundException();
            return createdAccount.First();
        }

        public ObjectId CreateGoogleAccount(string googleId, int gameId, Verification verification, DeviceInfo deviceInfo)
        {
            const string collectionName = "account_google";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
            {
                new BsonElement("googleId", googleId),
                new BsonElement("gid", gameId),
                new BsonElement("verification", verification.GetBsonElements()),
                new BsonElement("deviceInfo", deviceInfo.GetBsonElements())
            } as IEnumerable<BsonElement>));

            var accountsCollection = database.GetCollection<GoogleAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<GoogleAccountDocument>().Eq("googleId", googleId);
            var createdAccount = accountsCollection.Find(filter).First();
            return createdAccount._id;
        }
        public ObjectId CreateGoogleAccountWithPlayer(string playerName, string playerUid, string token, int gameId, Verification verification, DeviceInfo deviceInfo)
        {
            var playerObjectId = CreatePlayer(playerName, playerUid);
            BoltGameDatabaseProvider.Instance.CreatePlayerStats(playerObjectId.ToString());
            BoltGameDatabaseProvider.Instance.CreatePlayerFiles(playerObjectId.ToString());
            CreateDeviceInfo(deviceInfo);
            BoltGameDatabaseProvider.Instance.CreatePlayerInventory(playerObjectId);
            var accountObjectId = CreateGoogleAccount(token, gameId, verification, deviceInfo);
            SetPlayerForGoogleAccount(accountObjectId, playerObjectId.ToString());

            return playerObjectId;
        }

        public Task<ObjectId> CreateGoogleAccountWithPlayerAsync(string playerName, string playerUid, string token, int gameId, Verification verification, DeviceInfo deviceInfo, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => CreateGoogleAccountWithPlayer(playerName, playerUid, token, gameId, verification, deviceInfo), processName, processDescription, parentProcessId);
        }

        public ObjectId CreateTestAccount(string token, int gameId)
        {
            const string collectionName = "account_test";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
            {
                new BsonElement("token", token),
                new BsonElement("gid", gameId)
            } as IEnumerable<BsonElement>));

            var accountsCollection = database.GetCollection<TestAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<TestAccountDocument>().Eq("token", token);
            var createdAccount = accountsCollection.Find(filter).First();
            return createdAccount._id;
        }

        public Task<ObjectId> CreateTestAccountAsync(string token, int gameId)
        {
            return Async(() => CreateTestAccount(token, gameId));
        }

        public void SetPlayerForTestAccount(ObjectId accountId, string playerId)
        {
            const string collectionName = "account_test";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<TestAccountDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<TestAccountDocument>().Eq("_id", accountId);
            var update = new UpdateDefinitionBuilder<TestAccountDocument>().Set("playerId", playerId);

            collection.UpdateOne(filter, update);
        }

        public Task SetPlayerForTestAccountAsync(ObjectId accountId, string playerId)
        {
            return Async(() => SetPlayerForTestAccount(accountId, playerId));
        }

        public ObjectId CreateTestAccountWithPlayer(string playerName, string playerUid, string token, int gameId)
        {
            var playerObjectId = CreatePlayer(playerName, playerUid);
            var accountObjectId = CreateTestAccount(token, gameId);
            SetPlayerForTestAccount(accountObjectId, playerObjectId.ToString());

            return accountObjectId;
        }

        public Task<ObjectId> CreateTestAccountWithPlayerAsync(string playerName, string playerUid, string token, int gameId, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => CreateTestAccountWithPlayer(playerName, playerUid, token, gameId), processName, processDescription, parentProcessId);
        }

        #endregion
        #endregion
        #region PlayerGameEvent

        public ObjectId CreatePlayerGameEvent(string playerId)
        {
            const string collectionName = "player_game_events";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
            {
                new BsonElement("playerId", playerId),
                new BsonElement("currentLevel", 1),
                new BsonElement("points", 0)
            } as IEnumerable<BsonElement>));

            var playersCollection = database.GetCollection<BoltPlayerGameEventDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<BoltPlayerGameEventDocument>().Eq("playerId", playerId);
            var createdPlayer = playersCollection.Find(filter).First();
            return createdPlayer._id;
        }

        public BoltPlayerGameEventDocument GetGameEvent(ObjectId id)
        {
            const string collectionName = "player_game_events";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<BoltPlayerGameEventDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<BoltPlayerGameEventDocument>().Eq("playerId", id.ToString());
            return playersCollection.Find(filter).First();
        }

        #endregion

    }
    public class DeviceInfoNotFoundException : Exception
    {
    }
    public class AccountNotFoundException : Exception
    {
    }
    public class HashDocumentNotFoundException : Exception
    {
    }
}
