using System;
using System.Collections.Generic;
using System.Linq;
using MongoDB.Bson;
using StandRiseServer.RpcServer;

namespace StandRiseServer.MongoDB.Main
{
    [Serializable]
    public class PlayerStatsDocument : DocumentModelBase
    {
        public string playerId { get; set; }
        public BsonDocument stats { get; set; }
    }
    public static class PlayerStatsExtension
    {
        private static bool IsCustomWeapon(WeaponId weaponId)
        {
            return weaponId == WeaponId.CandyCane || weaponId == WeaponId.GrenadeSnowball || weaponId == WeaponId.SnowPistol || weaponId == WeaponId.SnowM40 || weaponId == WeaponId.SantaGrenadeSnowball || weaponId == WeaponId.SM1014Mincer || weaponId == WeaponId.Bat;
        }
        public static WeaponId[] GetBaseWeaponIds()
        {
            IEnumerable<WeaponId> source = Enum.GetValues(typeof(WeaponId)).Cast<WeaponId>();
            return source.Where((WeaponId weaponId) => !IsCustomWeapon(weaponId) && (int)weaponId <= 89).ToArray();
        }
        public static string WrapMode(string apiName, string gameMode)
        {
            return gameMode.ToLower() + "_" + apiName;
        }

        public static string WrapModeGun(string apiName, string gameMode, WeaponId weaponId)
        {
            return "gun_" + gameMode.ToLower() + "_" + weaponId.ToString().ToLower() + "_" + apiName;
        }
        public static List<BsonElement> GetAllNullStats()
        {
            List<string> gameModes = new List<string> 
            {
                "ArmsRace",
                "CaptureTheFlag",
                "DeathMatch",
                "Defuse",
                "RankedDefuse",
                "KingOfTheHill",
                "MadSanta",
                "Rampage",
                "SniperDuel",
                "SnowMadness"
            };
            List<BsonElement> list = new List<BsonElement>();
            WeaponId[] basse = GetBaseWeaponIds();
            foreach (string gameMode in gameModes)
            {
                list.Add(new BsonElement(WrapMode("damage", gameMode), 0));
                list.Add(new BsonElement(WrapMode("assists", gameMode), 0));
                list.Add(new BsonElement(WrapMode("deaths", gameMode), 0));
                list.Add(new BsonElement(WrapMode("games_played", gameMode), 0));
                list.Add(new BsonElement(WrapMode("headshots", gameMode), 0));
                list.Add(new BsonElement(WrapMode("hits", gameMode), 0));
                list.Add(new BsonElement(WrapMode("kills", gameMode), 0));
                list.Add(new BsonElement(WrapMode("shots", gameMode), 0));
                foreach (WeaponId weaponId in basse)
                {
                    list.Add(new BsonElement(WrapModeGun("shots", gameMode, weaponId), 0));
                    list.Add(new BsonElement(WrapModeGun("kills", gameMode, weaponId), 0));
                    list.Add(new BsonElement(WrapModeGun("hits", gameMode, weaponId), 0));
                    list.Add(new BsonElement(WrapModeGun("headshots", gameMode, weaponId), 0));
                    list.Add(new BsonElement(WrapModeGun("damage", gameMode, weaponId), 0));
                }
            }
            list.Add(new BsonElement("ranked_rank", 0));
            list.Add(new BsonElement("ranked_current_mmr", 500));
            list.Add(new BsonElement("ranked_ban_code", 0));
            list.Add(new BsonElement("ranked_ban_duration", 0));
            list.Add(new BsonElement("ranked_calibration_match_count", 0));
            list.Add(new BsonElement("ranked_last_match_status", 1));
            list.Add(new BsonElement("ranked_last_activity_time1", 0));
            list.Add(new BsonElement("ranked_last_activity_time2", 0));
            list.Add(new BsonElement("ranked_won_match_count",0));
            list.Add(new BsonElement("level_id", 0));
            list.Add(new BsonElement("level_xp", 0));
            return list;
        }
    }
}
