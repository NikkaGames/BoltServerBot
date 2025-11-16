using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Driver;
using StandRiseServer.MongoDB.Data;
using StandRiseServer.MongoDB.Game;
using StandRiseServer.MongoDB.Main;

namespace StandRiseServer.MongoDB
{
    public class BoltGameDatabaseProvider : BoltDatabaseProviderBase
    {
        public override BoltDatabaseType DatabaseType => BoltDatabaseType.Game;

        private const string BoltDatabaseName = "StandRise";

        public static BoltGameDatabaseProvider Instance { get; set; }
        protected override Task FilterDatabaseNames(List<string> databaseNames)
        {
            if (databaseNames == null)
                return base.FilterDatabaseNames(null);

            databaseNames.RemoveAll(s => s != "StandRise");
            return base.FilterDatabaseNames(databaseNames);
        }

        protected override Task FilterCollectionNames(string databaseName, List<string> collectionNames)
        {
            if (collectionNames == null)
                return base.FilterCollectionNames(databaseName, null);

            collectionNames.RemoveAll(s => s.StartsWith("system."));

            return base.FilterCollectionNames(databaseName, collectionNames);
        }

        #region Actions

        #region InventoryItemDefinition

        private const string InventoryItemDefinitionCollectionName = "inventory_item_definition";

        public BoltInventoryItemDefinitionDocument GetInventoryItemDefinition(int key, int gameId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryItemDefinitionDocument>(InventoryItemDefinitionCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<BoltInventoryItemDefinitionDocument>();
            var filter = filterBuilder.Eq("key", key) & filterBuilder.Eq("gid", gameId);
            return collection.Find(filter).FirstOrDefault();
        }

        public Task<BoltInventoryItemDefinitionDocument> GetInventoryItemDefinitionAsync(int key, int gameId, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => GetInventoryItemDefinition(key, gameId), processName, processDescription, parentProcessId);
        }

        public ObjectId CreateInventoryItemDefinition(BoltInventoryItemDefinitionCreationData definitionCreationData)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(InventoryItemDefinitionCollectionName);
            collection.InsertOne(definitionCreationData.GetDocument());

            var definitionsCollection = database.GetCollection<BoltInventoryItemDefinitionDocument>(InventoryItemDefinitionCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<BoltInventoryItemDefinitionDocument>();
            var filter = filterBuilder.Eq("key", definitionCreationData.Key) &
                         filterBuilder.Eq("gid", definitionCreationData.GameId);
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            return createdItemDefinition._id;
        }

        public Task<ObjectId> CreateInventoryItemDefinitionAsync(BoltInventoryItemDefinitionCreationData definitionCreationData, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => CreateInventoryItemDefinition(definitionCreationData), processName, processDescription, parentProcessId);
        }

        public void ReplaceInventoryItemDefinition(BoltInventoryItemDefinitionDocument definitionDocument)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryItemDefinitionDocument>(InventoryItemDefinitionCollectionName);
            var filter = new FilterDefinitionBuilder<BoltInventoryItemDefinitionDocument>().Eq("_id", definitionDocument._id);
            var result = collection.ReplaceOne(filter, definitionDocument);
            Logger.Debug(result);
        }

        public Task ReplaceInventoryItemDefinitionAsync(BoltInventoryItemDefinitionDocument definitionDocument, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => ReplaceInventoryItemDefinition(definitionDocument), processName, processDescription, parentProcessId);
        }

        public List<BoltInventoryItemDefinitionDocument> GetAllItemDefinitionsByType(uint inventoryItemTypeId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryItemDefinitionDocument>(InventoryItemDefinitionCollectionName);
            var inventoryDocument = collection.Find(new BsonDocument()).ToList();
            return inventoryDocument.OrderBy(o => o.key).ToList();
        }

        public Task<List<BoltInventoryItemDefinitionDocument>> GetAllItemDefinitionsByTypeAsync(uint inventoryItemTypeId, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => GetAllItemDefinitionsByType(inventoryItemTypeId), processName, processDescription, parentProcessId);
        }
        #endregion

        #region Avatars
        public string FindOrCreateAvatar(int[] avatar)
        {
            const string collectionName = "avatars";
            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<AvatarDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<AvatarDocument>().Eq("bytes", avatar);
            var documents = playersCollection.Find(filter);
            if (documents.CountDocuments() == 0)
            {
                string avatarId = Guid.NewGuid().ToString();
                var collection = database.GetCollection<BsonDocument>(collectionName);
                collection.InsertOne(new BsonDocument(new BsonElement[]
                {
                new BsonElement("avatarId", avatarId),
                new BsonElement("bytes", new BsonArray(avatar)),
                } as IEnumerable<BsonElement>));
                return avatarId;
            }
            return documents.First().avatarId;
        }
        public Axlebolt.Bolt.Protobuf2.AvatarBinary GetAvatar(string Id)
        {
            const string collectionName = "avatars";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<AvatarDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<AvatarDocument>().Eq("avatarId", Id);
            var document = playersCollection.Find(filter).First();
            byte[] rtt = new byte[document.bytes.Count()];
            rtt = document.bytes.Select(i => (byte)i.AsInt32).ToArray();
            return new Axlebolt.Bolt.Protobuf2.AvatarBinary { Id = Id, Avatar = Google.Protobuf.ByteString.CopyFrom(rtt, 0, rtt.Length) };
        }
        public Axlebolt.Bolt.Protobuf2.AvatarBinary[] GetAvatars(string[] ids)
        {
            return ids.Select(i => GetAvatar(i)).ToArray();
        }
        #endregion

        #region Stats

        public PlayerStatsDocument GetPlayerStatsDocument(string Id)
        {
            const string collectionName = "stats";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerStatsDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerStatsDocument>().Eq("playerId", Id);
            return playersCollection.Find(filter).First();
        }

        public ObjectId CreatePlayerStats(string playerId)
        {
            const string collectionName = "stats";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
            {
                new BsonElement("playerId", playerId),
                new BsonElement("stats", new BsonDocument(PlayerStatsExtension.GetAllNullStats()))
            } as IEnumerable<BsonElement>));

            var playersCollection = database.GetCollection<PlayerStatsDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerStatsDocument>().Eq("playerId", playerId);
            var createdPlayer = playersCollection.Find(filter).First();
            return createdPlayer._id;
        }

        public void StoreStat(ObjectId id, string Name, int value)
        {
            const string collectionName = "stats";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerStatsDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerStatsDocument>().Eq("playerId", id.ToString());
            var update = new UpdateDefinitionBuilder<PlayerStatsDocument>().Set("stats." + Name, value);
            playersCollection.UpdateOne(filter, update);
        }

        public void StoreStat(ObjectId id, Axlebolt.Bolt.Protobuf2.StorePlayerStat storePlayerStat)
        {
            const string collectionName = "stats";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<PlayerStatsDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<PlayerStatsDocument>().Eq("playerId", id.ToString());
            var update = new UpdateDefinitionBuilder<PlayerStatsDocument>().Set("stats." + storePlayerStat.Name, storePlayerStat.StoreInt);
            playersCollection.UpdateOne(filter, update);
        }

        public void StoreStat(Axlebolt.Bolt.Protobuf2.PlayerStats storePlayerStat)
        {
            const string collectionName = "stats";
            foreach (Axlebolt.Bolt.Protobuf2.StorePlayerStat abob in storePlayerStat.Stats)
            {
                StoreStat(ObjectId.Parse(storePlayerStat.PlayerId), abob);
            }

        }

        #endregion

        #region GameEvent

        public BoltGameEventDocument GetGameEvent(string code)
        {
            const string collectionName = "game_events";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<BoltGameEventDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<BoltGameEventDocument>().Eq("code", code);
            return playersCollection.Find(filter).First();
        }

        #endregion

        #region FileStorage
        public ObjectId CreatePlayerFiles(string playerId)
        {
            const string collectionName = "filestorage";

            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
            {
                new BsonElement("playerId", playerId),
                new BsonElement("files", new BsonDocument())
            } as IEnumerable<BsonElement>));

            var playersCollection = database.GetCollection<FileStoragesDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<FileStoragesDocument>().Eq("playerId", playerId);
            var createdPlayer = playersCollection.Find(filter).First();
            return createdPlayer._id;
        }
        public FileStoragesDocument GetFiles(ObjectId id)
        {
            const string collectionName = "filestorage";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<FileStoragesDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<FileStoragesDocument>().Eq("playerId", id.ToString());
            return playersCollection.Find(filter).First();
        }
        public void WriteOrCreateFile(ObjectId id, string fileName, byte[] file)
        {
            int[] rt = new int[file.Length];
            rt = file.Select(i => (int)i).ToArray();
            const string collectionName = "filestorage";

            var database = _client.GetDatabase(BoltDatabaseName);
            var playersCollection = database.GetCollection<FileStoragesDocument>(collectionName);
            var filter = new FilterDefinitionBuilder<FileStoragesDocument>().Eq("playerId", id.ToString());
            var fie = playersCollection.Find(filter).First();
            var update = new UpdateDefinitionBuilder<FileStoragesDocument>().Set("files." + fileName, new BsonArray(rt));
            playersCollection.UpdateOne(filter, update);
        }
        #endregion

        #region Friends
        private const string FriendCollectionName = "friends";

        public List<FriendDocument> GetPlayerFriends(string playerId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<FriendDocument>(FriendCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<FriendDocument>();
            var filter = filterBuilder.Eq("playerId", playerId) | filterBuilder.Eq("playerInitiatorId", playerId);
            var documents = definitionsCollection.Find(filter);
            if (documents.CountDocuments() == 0)
                return new List<FriendDocument>();
            return documents.ToList();
        }

        public FriendDocument CreatePlayerFriendDocument(FriendDocument friendDocument)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(FriendCollectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
                {
                new BsonElement("playerInitiatorId", friendDocument.playerInitiatorId),
                new BsonElement("playerId", friendDocument.playerId),
                new BsonElement("relationshipStatus", friendDocument.relationshipStatus),
                new BsonElement("lastTimeUpdate", (BsonDateTime)DateTime.Now)
                } as IEnumerable<BsonElement>));

            var definitionsCollection = database.GetCollection<FriendDocument>(FriendCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<FriendDocument>();
            var filter = filterBuilder.Eq("playerId", friendDocument.playerId) & filterBuilder.Eq("playerInitiatorId", friendDocument.playerInitiatorId);
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            return createdItemDefinition;
        }
        public void UpdatePlayerFriendDocument(string playerId, string friendId, FriendDocument friendDocument)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<FriendDocument>(FriendCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<FriendDocument>();
            var filter = (filterBuilder.Eq("playerId", playerId) & filterBuilder.Eq("playerInitiatorId", friendId)) | (filterBuilder.Eq("playerId", friendId) & filterBuilder.Eq("playerInitiatorId", playerId));
            friendDocument.lastTimeUpdate = (BsonDateTime)DateTime.Now;
            definitionsCollection.ReplaceOne(filter, friendDocument);
        }
        #endregion

        #region PlayerInventory

        private const string PlayerInventoryCollectionName = "inventory";

        public PlayerInventoryDocument GetPlayerInventoryDocument(ObjectId objectId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            return createdItemDefinition;
        }

        public void AddItemToPlayerInventoryDocument(ObjectId objectId, BoltInventoryItem boltInventoryItem, int itemId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var update = new UpdateDefinitionBuilder<PlayerInventoryDocument>().Set("InventoryItems." + itemId, boltInventoryItem.GetBsonElements());
            definitionsCollection.UpdateOne(filter, update);
        }

        public string AddItemToPlayerInventoryC(string objectId, BoltInventoryItem boltInventoryItem, int itemId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId);
            var update = new UpdateDefinitionBuilder<PlayerInventoryDocument>().Set("InventoryItems." + itemId, boltInventoryItem.GetBsonElements());
            definitionsCollection.UpdateOne(filter, update);
            return "Succeed";

        }
        public bool SetItemFlag(ObjectId objectId, int itemId, int flag)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var update = new UpdateDefinitionBuilder<PlayerInventoryDocument>().Set("InventoryItems." + itemId + ".flags", flag);
            definitionsCollection.UpdateOne(filter, update);
            return true;
        }
        public bool SetItemProperty(ObjectId objectId, int itemId, BoltInventoryItemProperty itemProperty)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var update = new UpdateDefinitionBuilder<PlayerInventoryDocument>().Set("InventoryItems." + itemId + ".properties." + itemProperty.Name, itemProperty.GetValue(itemProperty.Type));
            definitionsCollection.UpdateOne(filter, update);
            return true;
        }
        public bool SetItemProperties(ObjectId objectId, int itemId, BoltInventoryItemProperty[] itemProperties)
        {
            foreach (BoltInventoryItemProperty a in itemProperties) SetItemProperty(objectId, itemId, a);
            return true;
        }
        public void RemoveItemToPlayerInventoryDocument(ObjectId objectId, int itemId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var update = new UpdateDefinitionBuilder<PlayerInventoryDocument>().Unset("InventoryItems." + itemId);
            definitionsCollection.UpdateOne(filter, update);
        }

        public void CurrencyUpdate(ObjectId objectId, int num, double value)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var update = new UpdateDefinitionBuilder<PlayerInventoryDocument>().Set("Currencies." + num, value);
            definitionsCollection.UpdateOne(filter, update);
        }
        public bool IsEnoughFunds(string playerId, string currencyId, float much)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var inventoryCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", playerId);
            var inventories = inventoryCollection.Find(filter);
            if (inventories.CountDocuments() == 1)
            {
                var inventory = inventories.FirstOrDefault();
                if (inventory.Currencies.TryGetValue(currencyId, out var currency))
                {
                    if (currency.AsDouble >= much)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        public void CurrencyMinusValue(ObjectId objectId, int num, double buy)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            if (IsEnoughFunds(objectId.ToString(), num.ToString(), (float)buy))
                CurrencyUpdate(objectId, num, createdItemDefinition.Currencies[num.ToString()].AsDouble - buy);
            else
                throw new Exception();
        }
        public void CurrencyPlusValue(ObjectId objectId, int num, double buy)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            CurrencyUpdate(objectId, num, createdItemDefinition.Currencies[num.ToString()].AsDouble + buy);
        }
        public BoltInventoryItem? GetItemInPlayerInventoryByInvId(ObjectId objectId, RpcServer.Api.InventoryId id)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());

            var playerInventoryDocument = definitionsCollection.Find(filter).FirstOrDefault();

            if (playerInventoryDocument != null)
            {
                var inventoryItems = playerInventoryDocument.InventoryItems;
                var bsonInventoryItem = inventoryItems.FirstOrDefault(item => item.Value.AsBsonDocument.GetValue("itemDefinitionId").AsInt32 == (int)id);

                var inventoryItem = new BoltInventoryItem
                {
                    itemDefinitionId = bsonInventoryItem.Value.AsBsonDocument.GetValue("itemDefinitionId").AsInt32,
                    quantity = bsonInventoryItem.Value.AsBsonDocument.GetValue("quantity").AsInt32,
                    flags = bsonInventoryItem.Value.AsBsonDocument.GetValue("flags").AsInt32,
                    date = (BsonDateTime)bsonInventoryItem.Value.AsBsonDocument.GetValue("date").AsBsonDateTime.ToUniversalTime().Ticks
                };

                var propertiesValue = bsonInventoryItem.Value.AsBsonDocument.GetValue("properties");
                if (propertiesValue != null && propertiesValue.IsBsonDocument)
                {
                    var properties = propertiesValue.AsBsonDocument;
                    if (properties != null && properties.Values.Any())
                    {
                        inventoryItem.Properties = properties
                            .ToList()
                            .Select(property => property.GetBoltInventoryItemProperty())
                            .ToList();
                    }
                }

                return inventoryItem;
            }

            return null;
        }

        public BoltInventoryItem? GetItemInPlayerInventory(ObjectId objectId, int id)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", objectId.ToString());

            var playerInventoryDocument = definitionsCollection.Find(filter).FirstOrDefault();

            if (playerInventoryDocument != null)
            {
                var inventoryItems = playerInventoryDocument.InventoryItems;
                var bsonInventoryItem = inventoryItems.FirstOrDefault(item => item.Name == id.ToString());

                var inventoryItem = new BoltInventoryItem
                {
                    itemDefinitionId = bsonInventoryItem.Value.AsBsonDocument.GetValue("itemDefinitionId").AsInt32,
                    quantity = bsonInventoryItem.Value.AsBsonDocument.GetValue("quantity").AsInt32,
                    flags = bsonInventoryItem.Value.AsBsonDocument.GetValue("flags").AsInt32,
                    date = (BsonDateTime)bsonInventoryItem.Value.AsBsonDocument.GetValue("date").AsBsonDateTime.ToUniversalTime().Ticks
                };

                var propertiesValue = bsonInventoryItem.Value.AsBsonDocument.GetValue("properties");
                if (propertiesValue != null && propertiesValue.IsBsonDocument)
                {
                    var properties = propertiesValue.AsBsonDocument;
                    if (properties != null && properties.Values.Any())
                    {
                        inventoryItem.Properties = properties
                            .ToList()
                            .Select(property => property.GetBoltInventoryItemProperty())
                            .ToList();
                    }
                }

                return inventoryItem;
            }

            return null;
        }
        public ObjectId CreatePlayerInventory(ObjectId playerId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(PlayerInventoryCollectionName);
            BoltInventoryStarterPackDocument starterPack = GetBoltInventoryStarterPack();
            Dictionary<string, BsonDocument> boltInventoryItems = new Dictionary<string, BsonDocument>();
            for (int x = 0; x < starterPack.items.Count; x++)
            {
                boltInventoryItems.Add((x + 1).ToString(), new BoltInventoryItem { itemDefinitionId = starterPack.items[x].AsInt32, quantity = 1, flags = 0, date = (BsonDateTime)DateTime.Now }.GetBsonElements());
            }
            collection.InsertOne(new BsonDocument(new BsonElement[]
                {
                new BsonElement("playerId", playerId.ToString()),
                new BsonElement("Currencies", new BsonDocument(new BsonElement[] { new BsonElement("101", starterPack.currencies["101"]), new BsonElement("102", starterPack.currencies["102"]), } as IEnumerable<BsonElement>)),
                new BsonElement("InventoryItems", new BsonDocument(boltInventoryItems)),
                } as IEnumerable<BsonElement>));

            var definitionsCollection = database.GetCollection<PlayerInventoryDocument>(PlayerInventoryCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<PlayerInventoryDocument>();
            var filter = filterBuilder.Eq("playerId", playerId.ToString());
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            return createdItemDefinition._id;
        }

        public Task<ObjectId> CreatePlayerInventoryAsync(ObjectId objectId, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => CreatePlayerInventory(objectId), processName, processDescription, parentProcessId);
        }

        #endregion

        #region InventoryItemPropertDefinition

        private const string InventoryItemPropertyDefinitionCollectionName = "inventory_item_property_definition";

        public BoltInventoryItemPropertyDefinitionsDocument GetInventoryItemPropertyDefinition(int key, int gameId)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryItemPropertyDefinitionsDocument>(InventoryItemPropertyDefinitionCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<BoltInventoryItemPropertyDefinitionsDocument>();
            var filter = filterBuilder.Eq("key", key) & filterBuilder.Eq("gid", gameId);
            return collection.Find(filter).FirstOrDefault();
        }

        public Task<BoltInventoryItemPropertyDefinitionsDocument> GetInventoryItemPropertyDefinitionAsync(int key, int gameId, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => GetInventoryItemPropertyDefinition(key, gameId), processName, processDescription, parentProcessId);
        }

        public ObjectId CreateInventoryItemPropertyDefinition(BoltInventoryItemPropertyDefinitionCreationData definitionCreationData)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(InventoryItemPropertyDefinitionCollectionName);
            collection.InsertOne(definitionCreationData.GetDocument());

            var definitionsCollection = database.GetCollection<BoltInventoryItemPropertyDefinitionsDocument>(InventoryItemPropertyDefinitionCollectionName);
            var filterBuilder = new FilterDefinitionBuilder<BoltInventoryItemPropertyDefinitionsDocument>();
            var filter = filterBuilder.Eq("key", definitionCreationData.Key) &
                         filterBuilder.Eq("gid", definitionCreationData.GameId);
            var createdItemDefinition = definitionsCollection.Find(filter).First();
            return createdItemDefinition._id;
        }

        public Task<ObjectId> CreateInventoryItemPropertyDefinitionAsync(BoltInventoryItemPropertyDefinitionCreationData definitionCreationData, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => CreateInventoryItemPropertyDefinition(definitionCreationData), processName, processDescription, parentProcessId);
        }

        public void ReplaceInventoryItemPropertyDefinition(BoltInventoryItemPropertyDefinitionsDocument definitionDocument)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryItemPropertyDefinitionsDocument>(InventoryItemPropertyDefinitionCollectionName);
            var filter = new FilterDefinitionBuilder<BoltInventoryItemPropertyDefinitionsDocument>().Eq("_id", definitionDocument._id);
            var result = collection.ReplaceOne(filter, definitionDocument);
            Logger.Debug(result);
        }

        public Task ReplaceInventoryItemPropertyDefinitionAsync(BoltInventoryItemPropertyDefinitionsDocument definitionDocument, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => ReplaceInventoryItemPropertyDefinition(definitionDocument), processName, processDescription, parentProcessId);
        }

        public List<BoltInventoryItemPropertyDefinitionsDocument> GetAllItemPropertyDefinitions()
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryItemPropertyDefinitionsDocument>(InventoryItemPropertyDefinitionCollectionName);
            FilterDefinition<BoltInventoryItemPropertyDefinitionsDocument> filter = new FilterDefinitionBuilder<BoltInventoryItemPropertyDefinitionsDocument>().Empty;
            return collection.Find(filter).ToList();
        }

        public Task<List<BoltInventoryItemPropertyDefinitionsDocument>> GetAllItemPropertyDefinitionsAsync(string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => GetAllItemPropertyDefinitions(), processName, processDescription, parentProcessId);
        }
        #endregion

        #region InventoryStarterPack

        private const string InventoryStarterPackCollectionName = "inventory_starter_pack";

        public BoltInventoryStarterPackDocument GetBoltInventoryStarterPack()
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryStarterPackDocument>(InventoryStarterPackCollectionName);
            return collection.Find(new FilterDefinitionBuilder<BoltInventoryStarterPackDocument>().Empty).First();
        }

        public Task<BoltInventoryStarterPackDocument> GetBoltInventoryStarterPackAsync()
        {
            return Async(GetBoltInventoryStarterPack);
        }

        public Task<BoltInventoryStarterPackDocument> GetBoltInventoryStarterPackAsync(string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(GetBoltInventoryStarterPack, processName, processDescription, parentProcessId);
        }

        public void SetBoltInventoryStarterPack(BoltInventoryStarterPackDocument starterPackDocument)
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BoltInventoryStarterPackDocument>(InventoryStarterPackCollectionName);
            var filter = new FilterDefinitionBuilder<BoltInventoryStarterPackDocument>().Eq("_id", starterPackDocument._id);
            var result = collection.ReplaceOne(filter, starterPackDocument);
            Logger.Debug(result);
        }
        public void CreateBoltInventoryStarterPack()
        {
            var database = _client.GetDatabase(BoltDatabaseName);
            var collection = database.GetCollection<BsonDocument>(InventoryStarterPackCollectionName);
            collection.InsertOne(new BsonDocument(new BsonElement[]
                {
                new BsonElement("enabled", true),
                new BsonElement("gid", 1),
                new BsonElement("items", new BsonArray(new List<int> { 101 })),
                new BsonElement("currencies", new BsonDocument()),
                } as IEnumerable<BsonElement>));
        }
        public Task SetBoltInventoryStarterPackAsync(BoltInventoryStarterPackDocument starterPackDocument)
        {
            return Async(() => SetBoltInventoryStarterPack(starterPackDocument));
        }

        public Task SetBoltInventoryStarterPackAsync(BoltInventoryStarterPackDocument starterPackDocument, string processName, string processDescription = null, int parentProcessId = -1)
        {
            return Async(() => SetBoltInventoryStarterPack(starterPackDocument), processName, processDescription, parentProcessId);
        }

        #endregion
        #endregion

    }
}
