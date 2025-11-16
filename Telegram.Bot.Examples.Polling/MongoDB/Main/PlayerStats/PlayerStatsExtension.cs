using MongoDB.Bson;
using Axlebolt.Bolt.Protobuf2;
using System;

namespace StandRiseServer.MongoDB.Main.PlayerStats
{
    public static class PlayerStatsExtension
    {
        public static PlayerStat GetPlayerStat(this BsonElement bsonElement)
        {
            StatDefType statDefType = bsonElement.Value.BsonType.GetStatDefType();
            PlayerStat playerStat = new PlayerStat { Name = bsonElement.Name, Type = statDefType };
            switch (statDefType)
            {
                case StatDefType.Int:
                    playerStat.IntValue = bsonElement.Value.AsInt32;
                    break;
                case StatDefType.Float:
                    playerStat.FloatValue = (float)bsonElement.Value.ToDouble();
                    break;
            };
            return playerStat;
        }
        public static StatDefType GetStatDefType(this BsonType type)
        {
            switch (type)
            {
                case BsonType.Int32:
                    return StatDefType.Int;
                case BsonType.Double:
                    return StatDefType.Float;
            };
            throw new ArgumentOutOfRangeException();
        }
    }
}
