using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace StandRiseServer.MongoDB
{
    [Serializable]
    public abstract class DocumentModelBase
    {
        [BsonId]
        public ObjectId _id { get; set; }
    }
}
