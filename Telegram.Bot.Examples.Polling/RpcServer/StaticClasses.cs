using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.MongoDB.Game;
using Axlebolt.Bolt.Protobuf2;
using StandRiseServer.MongoDB.Game;

namespace StandRiseServer.RpcServer
{
    public class EnumMapper<TP, TO>
    {
        private static readonly Dictionary<TP, TO> OriginalMap;

        private static readonly Dictionary<TO, TP> ProtoMap;

        static EnumMapper()
        {
            Type protoType = typeof(TP);
            Type originalType = typeof(TO);
            OriginalMap = Enum.GetValues(typeof(TO)).Cast<TO>().ToDictionary((TO tp) => (TP)Enum.Parse(protoType, tp.ToString()));
            ProtoMap = Enum.GetValues(typeof(TP)).Cast<TP>().ToDictionary((TP tp) => (TO)Enum.Parse(originalType, tp.ToString()));
        }

        public static TO ToOriginal(TP proto)
        {
            return OriginalMap[proto];
        }

        public static TP ToProto(TO original)
        {
            return ProtoMap[original];
        }

        public static TO[] ToOriginal(TP[] proto)
        {
            return proto.Select(ToOriginal).ToArray();
        }

        public static TP[] ToProto(TO[] original)
        {
            return original.Select(ToProto).ToArray();
        }
    }
    public class Token { public ObjectId playerId; public string gameCode; public string gameVersion; }
    
    [Serializable]
    public class PlayerStatus
    {
        public PlayInGame playInGame { get; set; } = null;
        public OnlineStatus onlineStatus { get; set; } = OnlineStatus.StateOffline;
        public static Axlebolt.Bolt.Protobuf2.PlayerStatus GetByDocument(PlayerStatus bsonElements)
        {
            return new Axlebolt.Bolt.Protobuf2.PlayerStatus { OnlineStatus = (Axlebolt.Bolt.Protobuf2.OnlineStatus)bsonElements.onlineStatus, PlayInGame = bsonElements.playInGame != null ? PlayInGame.GetByDocument(bsonElements.playInGame) : null };
        }
        public enum OnlineStatus
        {
            StateOffline,
            StateOnline,
            StateBusy,
            StateAway,
            StateSnooze,
            StateLookingToTrade,
            StateLookingToPlay
        }
    }
    [Serializable]
    public class PlayInGame
    {
        public string gameCode { get; set; }
        public string gameVersion { get; set; }
        public string lobbyId { get; set; }
        public PhotonGame photonGame { get; set; }
        public static Axlebolt.Bolt.Protobuf2.PlayInGame GetByDocument(PlayInGame bsonElements)
        {
            return new Axlebolt.Bolt.Protobuf2.PlayInGame { GameCode = bsonElements.gameCode, GameVersion = bsonElements.gameVersion, LobbyId = bsonElements.lobbyId, PhotonGame = bsonElements.photonGame != null ? PhotonGame.GetByDocument(bsonElements.photonGame) : null };
        }
    }
    [Serializable]
    public class PhotonGame
    {
        public string region { get; set; }
        public string roomId { get; set; }
        public string appVersion { get; set; }
        public Dictionary<string,string> customProperties { get; set; }
        public static Axlebolt.Bolt.Protobuf2.PhotonGame GetByDocument(PhotonGame bsonElements)
        {
            return new Axlebolt.Bolt.Protobuf2.PhotonGame { Region = bsonElements.region, RoomId = bsonElements.roomId, AppVersion = bsonElements.appVersion };
        }
    }
        public static class StaticClasses
        {
            public static Dictionary<string, BoltLobby> Lobbies = new Dictionary<string, BoltLobby>();
            public static Dictionary<string, List<IEventSender>> EventSenders = new Dictionary<string, List<IEventSender>>();
            public static Dictionary<string, Token> Tokens = new Dictionary<string, Token>();
            public static Dictionary<string, PlayerStatus> PlayersStatus = new Dictionary<string, PlayerStatus>();
            public static Dictionary<TcpClient, string> Users = new Dictionary<TcpClient, string>();
            public static List<TcpClient> GameServerUsers = new List<TcpClient>();
        }
    }
