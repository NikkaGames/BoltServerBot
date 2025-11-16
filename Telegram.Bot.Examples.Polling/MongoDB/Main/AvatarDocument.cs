using MongoDB.Bson;
using System;

namespace StandRiseServer.MongoDB.Main
{
    [Serializable]
    public class AvatarDocument : DocumentModelBase
    {
        public string avatarId { get; set; }
        public BsonArray bytes { get; set; }
    }
}
