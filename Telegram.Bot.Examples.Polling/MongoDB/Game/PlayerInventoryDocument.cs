using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using Axlebolt.Bolt.Protobuf2;

namespace StandRiseServer.MongoDB.Game
{
    public class PlayerInventoryDocument : DocumentModelBase
    {
        public string playerId { get; set; }
        public BsonDocument Currencies { get; set; }
        public BsonDocument InventoryItems { get; set; }

        public PlayerInventory GetPlayerInventoryProto()
        {
            PlayerInventory playerInventory = new PlayerInventory();
            playerInventory.Currencies.Add(Currencies.Select(a => a.ToCurrency()));
            playerInventory.InventoryItems.Add(InventoryItems.Select(a => a.ToInventory()));
            return playerInventory;
        }
        public InventoryItem[] GetInventoryItemsProto(int[] itemDefinitionIds)
        {
            List<InventoryItem> items = new ();
            items.AddRange(InventoryItems.Select(a => a.ToInventory(itemDefinitionIds)));
            if (items.Count > 0)
            items.RemoveAll(a => a == null);
            return items.ToArray();
        }
    }

    public class PlayerStruct : DocumentModelBase
    {
        public string uid { get; set; }
        public string name { get; set; }
        public string avatarId { get; set; }
        public Int32 timeInGame { get; set; }
        public Boolean noDetectRoot { get; set; }
        public Boolean isBanned { get; set; }
        public string banCode { get; set; }
        public string banReason { get; set; }
        public BsonDateTime updateDate { get; set; }
        public BsonDateTime createDate { get; set; }
    }

    public class Currency
    {
        public float value { get; set; }

        public BsonDocument GetBsonElements()
        {
            return new BsonDocument(new BsonElement[]
                {
                    new BsonElement("value", value)
                }
                as IEnumerable<BsonElement>);
        }
    }
    public class BoltInventoryItem
    {
        public int id { get; set; }
        public int itemDefinitionId { get; set; }
        public int quantity { get; set; }
        public int flags { get; set; }
        public BsonDateTime date { get; set; }
        public List<BoltInventoryItemProperty> Properties { get; set; }
        public BoltInventoryItem()
        {
            Properties = new List<BoltInventoryItemProperty>();
        }
        public List<BsonElement> GetProperties()
        {
            if (Properties == null || Properties.Count == 0)
                return null;

            var props = new List<BsonElement>(Properties.Count);
            props.AddRange(Properties.Select(property => property.GetBsonElement()));

            return props;
        }

        public BsonDocument GetBsonElements()
        {
            return new BsonDocument(new BsonElement[]
                {
                    new BsonElement("itemDefinitionId", itemDefinitionId),
                    new BsonElement("quantity", quantity),
                    new BsonElement("flags", flags),
                    new BsonElement("date", date),
                    new BsonElement("properties", (GetProperties() != null) ? new BsonDocument(GetProperties()) : new BsonDocument())
                }
                as IEnumerable<BsonElement>);
        }
    }
    public class BoltInventoryItemProperty
    {
        public string Name { get; set; }
        public PropertyType Type { get; set; }
        public string Value { get; set; }
        public BsonElement GetBsonElement()
        {
            return new BsonElement(Name, GetValue(Type));
        }
        public BsonValue GetValue(PropertyType type)
        {
            var value = BsonValue.Create(Value);
            switch (type)
            {
                case PropertyType.Int:
                    return value.ToInt32();
                case PropertyType.Boolean:
                    return value.ToBoolean();
                case PropertyType.Float:
                    return value.ToDouble();
                case PropertyType.String:
                    return value;
            };
            throw new ArgumentOutOfRangeException();
        }
        public enum PropertyType
        {
            Int,
            Float,
            String,
            Boolean
        }

    }
}
