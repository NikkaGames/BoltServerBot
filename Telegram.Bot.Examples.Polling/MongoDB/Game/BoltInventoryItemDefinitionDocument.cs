using System;
using MongoDB.Bson;
using Axlebolt.Bolt.Protobuf2;
using System.Linq;
using System.Collections.Generic;

namespace StandRiseServer.MongoDB.Game
{
    [Serializable]
    public class BoltInventoryItemDefinitionDocument : BoltInventoryItemDocumentBase
    {
        public string displayName
        {
            get;
            set;
        }

        public int itemType
        {
            get;
            set;
        }

        public bool canBeTraded
        {
            get;
            set;
        }

        public int key
        {
            get;
            set;
        }

        public BsonDocument penalty
        {
            get;
            set;
        }

        public BsonArray buyPrice
        {
            get;
            set;
        }

        public BsonDocument properties
        {
            get;
            set;
        }

        public InventoryItemDefinition GetInventoryItemDefinition()
        {
            var item = new InventoryItemDefinition { Id = key, DisplayName = displayName, CanBeTraded = canBeTraded };
            item.BuyPrice.AddRange(buyPrice.Values.Select((a) => a.AsBsonDocument.ToCurrency()));
            item.Properties.Add(properties.GetDictionary());
            return item;
        }
    }
    public static class Helper
    {
        public static CurrencyAmount ToCurrency(this BsonDocument bsonElements)
        {
            return new CurrencyAmount { CurrencyId = bsonElements.GetValue("currencyId").AsInt32, Value = Convert.ToSingle(bsonElements.GetValue("value").ToDouble()) };
        }
        public static CurrencyAmount ToCurrency(this BsonElement bsonElement)
        {
            return new CurrencyAmount { CurrencyId = Convert.ToInt32(bsonElement.Name), Value = (float)bsonElement.Value.AsDouble };
        }
        private static float GetValue(this BsonValue value)
        {
            return Convert.ToSingle(value.AsDouble);
        }
        public static InventoryItem ToInventory(this BsonElement bsonElement)
        {
            BsonDocument bsonElements = bsonElement.Value.AsBsonDocument;
            var inventoryItem = new InventoryItem { Id = Convert.ToInt32(bsonElement.Name), ItemDefinitionId = bsonElements.GetValue("itemDefinitionId").AsInt32, Quantity = bsonElements.GetValue("quantity").AsInt32, Flags = bsonElements.GetValue("flags").AsInt32, Date = bsonElements.GetValue("date").AsBsonDateTime.ToUniversalTime().Ticks };
            if (bsonElements.TryGetValue("properties", out BsonValue value))
            {
                if (value.AsBsonDocument.Values.Count() != 0)
                inventoryItem.Properties.Add(value.AsBsonDocument.ToDictionary(a => a.Name, a => a.GetInventoryItemProperty()));
            }
            return inventoryItem;
        }
        public static InventoryItem? ToInventory(this BsonElement bsonElement,int[] itemDefinitionIds)
        {
            BsonDocument bsonElements = bsonElement.Value.AsBsonDocument;
            var inventoryItem = new InventoryItem { Id = Convert.ToInt32(bsonElement.Name), ItemDefinitionId = bsonElements.GetValue("itemDefinitionId").AsInt32, Quantity = bsonElements.GetValue("quantity").AsInt32, Flags = bsonElements.GetValue("flags").AsInt32, Date = bsonElements.GetValue("date").AsBsonDateTime.ToUniversalTime().Ticks };
            
            if (bsonElements.TryGetValue("properties", out BsonValue value))
            {
                if (value.AsBsonDocument.Values.Count() != 0)
                inventoryItem.Properties.Add(value.AsBsonDocument.ToDictionary(a => a.Name, a => a.GetInventoryItemProperty()));
            }
            int founds = 0;
            foreach (int itemDefinitionId in itemDefinitionIds)
            {
                if (inventoryItem.ItemDefinitionId == itemDefinitionId)
                founds++;
            }
            return founds > 0 ? inventoryItem : null;
        }
        public static BoltInventoryItem ToBoltInventory(this BsonElement bsonElement)
        {
            BsonDocument bsonElements = bsonElement.Value.AsBsonDocument;
            var inventoryItem = new BoltInventoryItem { id = Convert.ToInt32(bsonElement.Name), itemDefinitionId = bsonElements.GetValue("itemDefinitionId").AsInt32, quantity = bsonElements.GetValue("quantity").AsInt32, flags = bsonElements.GetValue("flags").AsInt32, date = bsonElements.GetValue("date").AsBsonDateTime };
            if (bsonElements.TryGetValue("properties", out BsonValue value))
            {
                if (value.AsBsonDocument.Values.Count() != 0)
                inventoryItem.Properties.AddRange(value.AsBsonDocument.Select(a => a.GetBoltInventoryItemProperty()).ToList());
            }
            return inventoryItem;
        }
        public static InventoryItem ToInventory(this BoltInventoryItem boltInventoryItem,int id)
        {
            var inventoryItem = new InventoryItem { Id = id, ItemDefinitionId = boltInventoryItem.itemDefinitionId, Quantity = boltInventoryItem.quantity, Flags = boltInventoryItem.flags, Date = boltInventoryItem.date.ToUniversalTime().Ticks };
                if (boltInventoryItem.Properties != null && boltInventoryItem.Properties.Count() != 0)
                    inventoryItem.Properties.Add(boltInventoryItem.Properties.ToDictionary(a => a.Name, a => a.GetInventoryItemProperty()));
            return inventoryItem;
        }
        public static InventoryItemProperty GetInventoryItemProperty(this BsonElement value)
        {
            InventoryItemProperty inventoryItemProperty = new InventoryItemProperty();
            switch (value.Value.BsonType)
            {
                case BsonType.Int32:
                    inventoryItemProperty.IntValue = value.Value.AsInt32;
                    inventoryItemProperty.Type = PropertyType.Int;
                    break;
                case BsonType.Double:
                    inventoryItemProperty.FloatValue = (float)value.Value.AsDouble;
                    inventoryItemProperty.Type = PropertyType.Float;
                    break;
                case BsonType.String:
                    inventoryItemProperty.StringValue = value.Value.AsString;
                    inventoryItemProperty.Type = PropertyType.String;
                    break;
                case BsonType.Boolean:
                    inventoryItemProperty.BooleanValue = value.Value.AsBoolean;
                    inventoryItemProperty.Type = PropertyType.Boolean;
                    break;
            }
            return inventoryItemProperty;
        }
        public static BoltInventoryItemProperty GetBoltInventoryItemProperty(this BsonElement value)
        {
            BoltInventoryItemProperty inventoryItemProperty = new BoltInventoryItemProperty();
            inventoryItemProperty.Name = value.Name;
            switch (value.Value.BsonType)
            {
                case BsonType.Int32:
                    inventoryItemProperty.Value = value.Value.AsInt32.ToString();
                    inventoryItemProperty.Type = BoltInventoryItemProperty.PropertyType.Int;
                    break;
                case BsonType.Double:
                    inventoryItemProperty.Value = ((float)value.Value.AsDouble).ToString();
                    inventoryItemProperty.Type = BoltInventoryItemProperty.PropertyType.Float;
                    break;
                case BsonType.String:
                    inventoryItemProperty.Value = value.Value.AsString;
                    inventoryItemProperty.Type = BoltInventoryItemProperty.PropertyType.String;
                    break;
                case BsonType.Boolean:
                    inventoryItemProperty.Value = value.Value.AsBoolean.ToString();
                    inventoryItemProperty.Type = BoltInventoryItemProperty.PropertyType.Boolean;
                    break;
            }
            return inventoryItemProperty;
        }
        public static InventoryItemProperty GetInventoryItemProperty(this BoltInventoryItemProperty value)
        {
            InventoryItemProperty inventoryItemProperty = new InventoryItemProperty();
            switch (value.Type)
            {
                case BoltInventoryItemProperty.PropertyType.Int:
                    inventoryItemProperty.IntValue = Convert.ToInt32(value.Value);
                    inventoryItemProperty.Type = PropertyType.Int;
                    break;
                case BoltInventoryItemProperty.PropertyType.Float:
                    inventoryItemProperty.FloatValue = Convert.ToSingle(value.Value);
                    inventoryItemProperty.Type = PropertyType.Float;
                    break;
                case BoltInventoryItemProperty.PropertyType.String:
                    inventoryItemProperty.StringValue = value.Value;
                    inventoryItemProperty.Type = PropertyType.String;
                    break;
                case BoltInventoryItemProperty.PropertyType.Boolean:
                    inventoryItemProperty.BooleanValue = Convert.ToBoolean(value.Value);
                    inventoryItemProperty.Type = PropertyType.Boolean;
                    break;
            }
            return inventoryItemProperty;
        }
        public static InventoryItemPropertyDefinition GetPropertyDefinition(this BsonDocument bsonElements, string name)
        {
            return new InventoryItemPropertyDefinition { Name = name, PropertyType = (PropertyType)bsonElements.GetValue("propertyType").AsInt32, SaveInTrade = bsonElements.GetValue("saveInTrade").AsBoolean, SetByType = (PropertySetByType)bsonElements.GetValue("setByType").AsInt32 };
        }
        public static Dictionary<string,string> GetDictionary(this BsonDocument bsonElements)
        {
            return bsonElements.ToDictionary(x => x.Name, x => { if (x.Name.StartsWith("p")) return x.Value.AsDouble.ToString(); return x.Value.ToString(); });
        }
    }
}
