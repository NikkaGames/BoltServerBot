using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson;
using Axlebolt.Bolt.Protobuf2;
using StandRiseServer.MongoDB.Main;
using StandRiseServer.RpcServer.Api;

namespace StandRiseServer.MongoDB.Game
{
    public class FriendDocument : DocumentModelBase
    {
		public string playerInitiatorId { get; set; }
		public string playerId { get; set; }
		public RelationshipStatusCustom relationshipStatus { get; set; }
		public BsonDateTime lastTimeUpdate { get; set; }


	}
	public enum RelationshipStatusCustom
	{
		None = 0,
		Blocked = 1,
		Request = 2,
		Friend = 3,
		Ignored = 4
	}
	public static class FriendHelper
    {
		public static RelationshipStatus GetRelationshipStatus(this RelationshipStatusCustom ex, bool isInitiator)
        {
			switch (ex)
            {
				case RelationshipStatusCustom.Request:
					if (!isInitiator) return RelationshipStatus.RequestInitiator;
					return RelationshipStatus.RequestRecipient;
				case RelationshipStatusCustom.None: return RelationshipStatus.None;
				case RelationshipStatusCustom.Blocked: if (isInitiator) return RelationshipStatus.Blocked; return RelationshipStatus.None;
				case RelationshipStatusCustom.Friend: return RelationshipStatus.Friend;
				case RelationshipStatusCustom.Ignored: if (isInitiator) return RelationshipStatus.RequestInitiator; return RelationshipStatus.Ignored;
				default: throw new ArgumentOutOfRangeException("RelationshipStatusCustom");
			}
        }
		public static RelationshipStatusCustom GetRelationshipStatusCustom(this RelationshipStatus ex)
		{
			switch (ex)
			{
				case RelationshipStatus.RequestInitiator: return RelationshipStatusCustom.Request;
				case RelationshipStatus.RequestRecipient: return RelationshipStatusCustom.Request;
				case RelationshipStatus.None: return RelationshipStatusCustom.None;
				case RelationshipStatus.Blocked: return RelationshipStatusCustom.Blocked;
				case RelationshipStatus.Friend: return RelationshipStatusCustom.Friend;
				case RelationshipStatus.Ignored: return RelationshipStatusCustom.Ignored;
				default: throw new ArgumentOutOfRangeException("RelationshipStatusCustom");
			}
		}
		public static Player GetPlayer(string playerId)
        {
			PlayerDocument playerDocument = BoltMainDatabaseProvider.Instance.GetPlayerDocument(ObjectId.Parse(playerId));
			return new Player
			{
				Id = playerDocument._id.ToString(),
				Uid = playerDocument.uid,
				Name = playerDocument.name,
				AvatarId = playerDocument.avatarId,
				TimeInGame = playerDocument.timeInGame,
				RegistrationDate = playerDocument.createDate.MillisecondsSinceEpoch,
				PlayerStatus = StandRiseServer.RpcServer.StaticClasses.PlayersStatus.ContainsKey(playerDocument._id.ToString()) ? RpcServer.StaticClasses.PlayersStatus[playerDocument._id.ToString()].GetPlayerStatusProto() : new RpcServer.PlayerStatus().GetPlayerStatusProto()
			};
		}
		public static Player GetPlayer(PlayerDocument playerDocument)
		{
			return new Player
			{
				Id = playerDocument._id.ToString(),
				Uid = playerDocument.uid,
				Name = playerDocument.name,
				AvatarId = playerDocument.avatarId,
				TimeInGame = playerDocument.timeInGame,
				RegistrationDate = playerDocument.createDate.MillisecondsSinceEpoch,
				PlayerStatus = StandRiseServer.RpcServer.StaticClasses.PlayersStatus.ContainsKey(playerDocument._id.ToString()) ? RpcServer.StaticClasses.PlayersStatus[playerDocument._id.ToString()].GetPlayerStatusProto() : new RpcServer.PlayerStatus().GetPlayerStatusProto()
			};
		}
		public static PlayerFriend GetPlayerFriend(this FriendDocument a, string playerId)
        {
			return new PlayerFriend { Player = a.playerInitiatorId == playerId ? GetPlayer(a.playerId) : GetPlayer(a.playerInitiatorId), RelationshipStatus = a.relationshipStatus.GetRelationshipStatus(a.playerId != playerId), LastRelationshipUpdate = a.lastTimeUpdate.MillisecondsSinceEpoch };
		}
		public static PlayerFriend GetPlayerFriend(this BoltFriend a)
        {
			return new PlayerFriend { Player = GetPlayer(a.GetPlayerDocument()), RelationshipStatus = RelationshipStatus.None, LastRelationshipUpdate = 0L };
		}
		public static PlayerFriend GetPlayerFriend(this PlayerDocument a)
		{
			return new PlayerFriend { Player = GetPlayer(a), RelationshipStatus = RelationshipStatus.None, LastRelationshipUpdate = 0 };
		}
		public static PlayerFriend GetPlayerFriend(this PlayerDocument a, string playerId)
		{
			List<PlayerFriend> playerFriends = GetPlayerFriends(playerId);
			PlayerFriend playerFriend = playerFriends.FirstOrDefault(e => e.Player.Id == a._id.ToString());
			return playerFriend != null ? playerFriend : a.GetPlayerFriend();
		}
		public static bool IsContainsFriend(this PlayerDocument a, string playerId)
		{
			List<PlayerFriend> playerFriends = GetPlayerFriends(playerId);
			PlayerFriend playerFriend = playerFriends.FirstOrDefault(e => e.Player.Id == a._id.ToString());
			return playerFriend != null && playerFriend.RelationshipStatus == RelationshipStatus.Friend;
		}
		public static List<PlayerFriend> GetPlayerFriends(string playerId)
        {
			List<FriendDocument> playerFriends = BoltGameDatabaseProvider.Instance.GetPlayerFriends(playerId);
			return playerFriends.Select(a => new PlayerFriend { Player = a.playerInitiatorId == playerId ? GetPlayer(a.playerId) : GetPlayer(a.playerInitiatorId), RelationshipStatus = a.relationshipStatus.GetRelationshipStatus(a.playerInitiatorId == playerId), LastRelationshipUpdate = a.lastTimeUpdate.MillisecondsSinceEpoch }).ToList();
		}
    }
}
