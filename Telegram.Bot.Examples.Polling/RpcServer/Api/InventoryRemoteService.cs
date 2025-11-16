using Axlebolt.RpcSupport.Protobuf;
using System.Runtime.InteropServices;
using Amazon.Runtime.Internal.Transform;
using System;
using System.Collections.Generic;
using StandRiseServer.MongoDB.Game;
using StandRiseServer.MongoDB;
using Axlebolt.Bolt.Protobuf2;
using System.Linq;
using MongoDB.Bson;
using static System.Enum;

namespace StandRiseServer.RpcServer.Api
{
	public class RandomGenerator
	{
		private Random random;
		private Dictionary<SkinValue, double> dropChances;
		private readonly Dictionary<CurrencyAmount, double> _currencyChances = new();
		private readonly Dictionary<InventoryId, double> _boxAndCaseChances = new();
		private readonly Dictionary<InventoryId, double> _itemsChances = new();
		private readonly Dictionary<InventoryId, double> _giftBoxDropChances = new();
		private readonly Dictionary<InventoryId, double> _caseProbabilities = new();
		private readonly Dictionary<InventoryId, double> _boxProbabilities = new();
		private readonly Dictionary<InventoryId, double> _secretProbabilities = new();
		public static BoltInventoryItemDefinitionDocument[] definitions;
		public static List<CurrencyAmount> Currencies = new();
		public Dictionary<InventoryId, double> GiftBoxDropChances => _giftBoxDropChances;
		private int statTrakChance;
		public RandomGenerator()
		{
			random = new Random();
			dropChances = new Dictionary<SkinValue, double>();
			if (definitions == null)
				AddDefinitions(BoltGameDatabaseProvider.Instance.GetAllItemDefinitionsByType(0).ToArray());
			statTrakChance = 20;
		}

		public void AddDropChance(SkinValue itemType, double chance)
		{
			dropChances[itemType] = chance;
		}
		public void AddCurrencyLuckChance(CurrencyAmount currency, double chance)
		{
			Currencies.Add(currency);
			_currencyChances[currency] = chance;
		}

		public void AddBoxAndChance(InventoryId boxId, double chance)
		{
			_boxProbabilities[boxId] = chance;
		}

		public void AddCaseAndChance(InventoryId caseId, double chance)
		{
			_caseProbabilities[caseId] = 1000;
		}

		public void AddSkinsInGameChance(InventoryId inventoryId, double chance)
		{
			_secretProbabilities[inventoryId] = 1000;
		}

		public void ClearCurrencyLuckChances()
		{
			Currencies.Clear();
			_currencyChances.Clear();
		}

		public void AddItemsLuckChance(InventoryId currency, double chance)
		{
			_itemsChances[currency] = chance;
		}

		private void ClearItemsLuckChances()
		{
			_itemsChances.Clear();
		}

		public void AddGiftBox2018DropChance(InventoryId itemId, double chance)
		{
			_giftBoxDropChances[itemId] = 1000;
		}
		public void AddDefinitions(BoltInventoryItemDefinitionDocument[] Definitions)
		{
			definitions = Definitions;
		}
		public BoltInventoryItem? GetRandomItem(CollectionId collectionId)
		{
			double totalChances = 0;

			foreach (var chance in dropChances.Values)
			{
				totalChances += chance;
			}

			double randomChance = random.NextDouble() * totalChances;
			double accumulatedChances = 0;

			foreach (var item in dropChances)
			{
				accumulatedChances += item.Value;

				if (randomChance < accumulatedChances)
				{
					BoltInventoryItemDefinitionDocument boltInventoryItemDefinition = GetRandomItem(item.Key, collectionId);
					BoltInventoryItem boltInventoryItem = new BoltInventoryItem { itemDefinitionId = boltInventoryItemDefinition.key, date = (BsonDateTime)DateTime.Now, flags = 0, quantity = 1 };
					if (boltInventoryItemDefinition.IsStattrack())
						boltInventoryItem.Properties.Add(new BoltInventoryItemProperty { Name = "stattrack_value", Type = BoltInventoryItemProperty.PropertyType.Int, Value = "0" });
					return boltInventoryItem;
				}
			}

			return null;
		}
		private BoltInventoryItem? GetRandomSecretItem()
		{
			var totalChances = dropChances.Values.Sum();

			var randomChance = random.NextDouble() * totalChances;
			double accumulatedChances = 0;

			foreach (var item in dropChances)
			{
				accumulatedChances += item.Value;

				if (randomChance < accumulatedChances)
				{
					var boltInventoryItemDefinition = GetRandomSecretItem(BoltGameDatabaseProvider.Instance.GetInventoryItemDefinition((int)item.Key, 0));
					var boltInventoryItem = new BoltInventoryItem { itemDefinitionId = boltInventoryItemDefinition.key, date = DateTime.UtcNow, flags = 0, quantity = 1 };
					if (boltInventoryItemDefinition.IsStattrack())
						boltInventoryItem.Properties.Add(new BoltInventoryItemProperty { Name = "stattrack_value", Type = BoltInventoryItemProperty.PropertyType.Int, Value = "25343" });
					return boltInventoryItem;
				}
			}

			return null;
		}
		public BoltInventoryItem GetRandomGiftBoxItem()
		{
			var totalChances = _giftBoxDropChances.Values.Sum();

			var randomChance = random.NextDouble() * totalChances;
			double accumulatedChances = 0;

			foreach (var item in _giftBoxDropChances)
			{
				accumulatedChances += item.Value;

				if (randomChance < accumulatedChances)
				{
					var boltInventoryItemDefinition = GetRandomGbItem(item.Key);
					var boltInventoryItem = new BoltInventoryItem { itemDefinitionId = boltInventoryItemDefinition.key, date = DateTime.UtcNow, flags = 0, quantity = 1 };
					return boltInventoryItem;
				}
			}

			return null;
		}
		public (BoltInventoryItem[], CurrencyAmount[]) GetRandomDropInGame(bool pro)
		{
			var ret = (Array.Empty<BoltInventoryItem>(), Array.Empty<CurrencyAmount>());
			var list = new List<BoltInventoryItem>();
			var list2 = new List<CurrencyAmount>();
			if (!pro)
			{
				var caseDrop = GetRandomCaseDrop();
				var boxDrop = GetRandomBoxDrop();
				var currencies = GetRandomCurrenciesDrop();
				if (caseDrop == null && boxDrop == null)
				{
					if (currencies != null)
					{
						foreach (var currency in currencies)
						{
							list2.Add(currency);
						}
					}
				}
				else if (caseDrop != null)
				{
					list.Add(caseDrop);
				}
				else if (caseDrop == null && boxDrop != null)
				{
					list.Add(boxDrop);
				}
			}
			else
			{
				var caseDrop = GetRandomCaseDrop();
				var boxDrop = GetRandomBoxDrop();
				var currencies = GetRandomCurrenciesDrop();
				var secret = GetRandomSecretItem();
				if (caseDrop == null && boxDrop == null)
				{
					if (secret != null)
					{
						list.Add(secret);
					}
					else
					{
						if (currencies != null)
						{
							foreach (var currency in currencies)
							{
								list2.Add(currency);
							}
						}
					}
				}
				else if (caseDrop != null)
				{
					list.Add(caseDrop);
				}
				else if (caseDrop == null && boxDrop != null)
				{
					list.Add(boxDrop);
				}
			}
			ret.Item1 = list.ToArray();
			ret.Item2 = list2.ToArray();
			return ret;
		}

		private BoltInventoryItem? GetRandomCaseDrop()
		{
			var totalChances = _caseProbabilities.Values.Sum();

			var randomChance = random.NextDouble() * totalChances;

			var accumulatedChances = 0d;

			foreach (var kvp in _caseProbabilities)
			{
				accumulatedChances += kvp.Value;

				if (randomChance < accumulatedChances)
				{
					return new BoltInventoryItem { itemDefinitionId = (int)kvp.Key, date = DateTime.UtcNow, flags = 0, quantity = 1 };
				}
			}

			return null;
		}

		private BoltInventoryItem? GetRandomBoxDrop()
		{
			var totalChances = _caseProbabilities.Values.Sum();

			var randomChance = random.NextDouble() * totalChances;

			var accumulatedChances = 0d;

			foreach (var kvp in _caseProbabilities)
			{
				accumulatedChances += kvp.Value;

				if (randomChance < accumulatedChances)
				{
					return new BoltInventoryItem { itemDefinitionId = (int)kvp.Key, date = DateTime.UtcNow, flags = 0, quantity = 1 };
				}
			}

			return null;
		}
		public CurrencyAmount[]? GetRandomCurrenciesDrop()
		{
			var currencies = new List<CurrencyAmount>();

			var totalChances = _currencyChances.Values.Sum();
			var hasAdditionalReward = random.NextDouble() < 0.1; // 20% chance

			var randomChance = random.NextDouble() * totalChances;

			var accumulatedChances = 0d;

			foreach (var item in _currencyChances)
			{
				accumulatedChances += item.Value;

				if (randomChance < accumulatedChances)
				{
					var currency = GetRandomCurrencyItem();
					currencies.Add(currency);
					ClearCurrencyLuckChances();
					break; // Stop after one currency reward
				}
			}

			if (hasAdditionalReward)
			{
				var additionalCurrency = GetRandomCurrencyItem();
				currencies.Add(additionalCurrency);
			}

			return currencies.Count > 0 ? currencies.ToArray() : null;
		}
		public BoltInventoryItem? GetRandomBoxItem(CollectionId collectionId)
		{
			double totalChances = 0;

			foreach (var chance in dropChances.Values)
			{
				totalChances += chance;
			}

			double randomChance = random.NextDouble() * totalChances;
			double accumulatedChances = 0;

			foreach (var item in dropChances)
			{
				accumulatedChances += item.Value;

				if (randomChance < accumulatedChances)
				{
					BoltInventoryItemDefinitionDocument boltInventoryItemDefinition = GetRandomBoxItem(item.Key, collectionId);
					BoltInventoryItem boltInventoryItem = new BoltInventoryItem { itemDefinitionId = boltInventoryItemDefinition.key, date = (BsonDateTime)DateTime.Now, flags = 0, quantity = 1 };
					return boltInventoryItem;
				}
			}

			return null;
		}
		private BoltInventoryItemDefinitionDocument GetRandomItem(SkinValue skinValue, CollectionId collectionId)
		{
			List<BoltInventoryItemDefinitionDocument> items = GetRandomItems().ToList();
			items.RemoveAll(a => a.GetSkinValue() != skinValue || a.GetCollectionId() != collectionId);
			if (items.Count == 0)
			{
				items = GetRandomItems().ToList();
				items.RemoveAll(a => a.GetSkinValue() != skinValue || a.GetCollectionId() != collectionId);
			}
			int randomValue = new Random().Next(0, items.Count - 1);
			return items[randomValue];
		}
		private BoltInventoryItemDefinitionDocument GetRandomBoxItem(SkinValue skinValue, CollectionId collectionId)
		{
			List<BoltInventoryItemDefinitionDocument> items = GetRandomItems().ToList();
			items.RemoveAll(a => { return a.GetSkinValue() != skinValue || a.GetCollectionId() != collectionId || a.IsStattrack(); });
			int randomValue = new Random().Next(0, items.Count - 1);
			return items[randomValue];
		}
		private CurrencyAmount[] GetRandomCurrencies()
		{
			var random = new Random();
			return Currencies.Select(_ => random.Next(Currencies.Count)).Select(randomIndex => Currencies[randomIndex]).ToArray();
		}
		private BoltInventoryItemDefinitionDocument GetRandomSecretItem(BoltInventoryItemDefinitionDocument def)
		{
			var items = GetRandomItems().ToList();
			var value = def.properties.FirstOrDefault(x => x.Name == "value");
			var collection = def.properties.FirstOrDefault(x => x.Name == "collection");
			if (!TryParse<CollectionId>(collection.Value.AsString, out var collectionId) ||
				!TryParse<SkinValue>(value.Value.AsString, out var skinValue)) return null;
			items.RemoveAll(a => a.GetSkinValue() != skinValue || a.GetCollectionId() != collectionId);
			if (items.Count == 0)
			{
				items = GetRandomItems().ToList();
				items.RemoveAll(a => a.GetSkinValue() != skinValue || a.GetCollectionId() != collectionId);
			}
			var randomValue = new Random().Next(0, items.Count - 1);
			return items[randomValue];
		}

		private CurrencyAmount GetRandomCurrencyItem()
		{
            /*var items = GetRandomCurrencies().ToList();
			if (items.Count == 0)
			{
				items = GetRandomCurrencies().ToList();
			}
            int randomValue = new Random().Next(0, items.Count - 1);*/
            CurrencyAmount currencyAmount = new CurrencyAmount();
			currencyAmount.Value = 69;
			currencyAmount.OldValue = 69;
			currencyAmount.CurrencyId = 101;
            return currencyAmount;
		}

		private BoltInventoryItemDefinitionDocument GetRandomGbItem(InventoryId id)
		{
			var items = GetRandomItems().ToList();
			items.RemoveAll(a => a.key != (int)id);
			if (items.Count == 0)
			{
				items = GetRandomItems().ToList();
				//items.RemoveAll(a => a.key != (int)id);
			}
			var randomValue = new Random().Next(0, items.Count - 1);
            
			return items[randomValue];
		}
		private BoltInventoryItemDefinitionDocument[] GetRandomItems()
		{

			Random random = new Random();
			List<BoltInventoryItemDefinitionDocument> randomItems = new List<BoltInventoryItemDefinitionDocument>();

			for (int i = 0; i < definitions.Length; i++)
			{
				int randomIndex = random.Next(definitions.Length);
				BoltInventoryItemDefinitionDocument randomItem = definitions[randomIndex];
				randomItems.Add(randomItem);
			}
			return randomItems.ToArray();
		}
		private static int CalculateWeight(BoltInventoryItemDefinitionDocument definition)
		{
			int num = (int)(7 - definition.GetSkinValue());
			return num * num;
		}
	}
	#region Trash
	public class SkinComparer : IComparer<BoltInventoryItemDefinitionDocument>
	{
		public int Compare(BoltInventoryItemDefinitionDocument x, BoltInventoryItemDefinitionDocument y)
		{
			if (x == null && y == null)
			{
				return 0;
			}
			if (x == null)
			{
				return -1;
			}
			if (y == null)
			{
				return 1;
			}
			if (x.GetSkinValue() == y.GetSkinValue())
			{
				return 0;
			}
			return x.GetSkinValue().CompareTo(y.GetSkinValue());
		}
	}
	public enum SkinValue
	{
		None = 0,
		Common = 1,
		Uncommon = 2,
		Rare = 3,
		Epic = 4,
		Legendary = 5,
		Arcane = 6
	}
	public enum InventoryId
	{
		None = 0,
		MedalAssistanceBronze = 100,
		MedalAssistanceSilver = 101,
		MedalAssistanceGold = 102,
		MedalAssistancePlatinum = 103,
		MedalAssistanceBrilliant = 104,
		MedalVeteran2018Bronze = 105,
		MedalVeteran2018Silver = 106,
		MedalVeteran2018Gold = 107,
		MedalVeteran2018Platinum = 108,
		MedalVeteran2019Bronze = 109,
		MedalVeteran2019Silver = 110,
		MedalVeteran2019Gold = 111,
		MedalVeteran2019Platinum = 112,
		Medal2YearsSilver = 113,
		Medal2YearsGold = 114,
		MedalCompetitiveBronze = 115,
		MedalCompetitiveSilver = 116,
		MedalCompetitiveGold = 117,
		MedalCompetitivePlatinum = 118,
		MedalCompetitiveBrilliant = 119,
		MedalNewYearMadness2020Bronze = 120,
		MedalNewYearMadness2020Silver = 121,
		MedalNewYearMadness2020Gold = 122,
		MedalNewYearMadness2020Platinum = 123,
		MedalNewYearMadness2020Brilliant = 124,
		OriginCase = 301,
		FuriousCase = 302,
		RivalCase = 303,
		FableCase = 304,
		OriginBox = 401,
		FuriousBox = 402,
		RivalBox = 403,
		FableBox = 404,
		GiftNewYear2019 = 501,
		TwoYearsEventGoldPass = 601,
		NewYearMadness2020GoldPass = 602,
		Halloween2019StickersPack = 701,
		GoldSkull = 1101,
		Punisher = 1102,
		MadBat = 1103,
		InfernalSkull = 1104,
		Ghoul = 1105,
		Batrider = 1106,
		GangstaPumpkin = 1107,
		Snot = 1108,
		Devilish = 1109,
		HurryGhost = 1110,
		Feed = 1111,
		Anticamper = 1112,
		S1001 = 1113,
		BloodyClown = 1114,
		Ghosty = 1115,
		Mummy = 1116,
		Rush = 1117,
		EvilPumpkin = 1118,
		Zombie = 1119,
		Dracula = 1120,
		G22PixelCamouflage = 11001,
		G22Nest = 11002,
		G22Pattern = 11005,
		G22Inferno = 11006,
		G22FrostWyrm = 11008,
		G22NestStatTrack = 1011002,
		G22FrostWyrmStatTrack = 1011008,
		USP_2Years = 12002,
		USP_2YearsRed = 12003,
		P350Cyber = 13001,
		P350Savannah = 13002,
		P350ForestSpirit = 13003,
		P350Rally = 13004,
		P350Skull = 13005,
		P350CyberStatTrack = 1013001,
		P350ForestSpiritStatTrack = 1013003,
		P350RallyStatTrack = 1013004,
		UMP45Cyberpunk = 32001,
		UMP45Pixel = 32002,
		UMP45Shark = 32003,
		UMP45Winged = 32004,
		UMP45Beast = 32005,
		UMP45Iron = 32006,
		UMP45CyberpunkStatTrack = 1032001,
		UMP45SharkStatTrack = 1032003,
		UMP45WingedStatTrack = 1032004,
		UMP45BeastStatTrack = 1032005,
		MP7Offroad = 34001,
		MP7Arcade = 34002,
		MP7_2Years = 34003,
		MP7_2YearsRed = 34004,
		MP7OffroadStatTrack = 1034001,
		MP7ArcadeStatTrack = 1034002,
		P90Radiation = 35001,
		P90Ghoul = 35002,
		P90Fury = 35003,
		P90Pilot = 35004,
		P90GhoulStatTrack = 1035002,
		DeagleCaptainMorgan = 15001,
		DeagleBlood = 15002,
		DeaglePredator = 15003,
		DeagleRedDragon = 15004,
		DeagleWinner = 15005,
		DeagleDragonGlass = 15006,
		DeagleThunder = 15007,
		DeaglePredatorStatTrack = 1015003,
		DeagleRedDragonStatTrack = 1015004,
		DeagleDragonGlassStatTrack = 1015006,
		AKRTreasureHunter = 44002,
		AKRTiger = 44003,
		AKRSport = 44004,
		AKRNecromancer = 44005,
		AKRCarbon = 44006,
		AKR_2Years = 44007,
		AKRTreasureHunterStatTrack = 1044002,
		AKRSportStatTrack = 1044004,
		AKRCarbonStatTrack = 1044006,
		AKRNecromancerStatTrack = 1044005,
		AKR12Railgun = 45001,
		AKR12PixelCamouflage = 45002,
		AKR12Mechanic = 45003,
		AKR12Aurora = 45004,
		AKR12RailgunStatTrack = 1045001,
		AKR12PixelCamouflageStatTrack = 1045002,
		M4Predator = 46001,
		M4Necromancer = 46002,
		M4Tiger = 46003,
		M4Pro = 46006,
		M4GrandPrix = 46007,
		M4NecromancerStatTrack = 1046002,
		M4ProStatTrack = 1046006,
		M4GrandPrixStatTrack = 1046007,
		M16Camouflage = 47001,
		M16Winged = 47002,
		M16Facet = 47003,
		M16WingedStatTrack = 1047002,
		FamasBeagle = 48001,
		FamasFury = 48002,
		FamasHull = 48003,
		FamasBeagleStatTrack = 1048001,
		FamasFuryStatTrack = 1048002,
		FamasHullStatTrack = 1048003,
		AWMSport = 51001,
		AWMPhoenix = 51002,
		AWMGear = 51003,
		AWMScratch = 51004,
		AWMGenesis = 51007,
		AWM_2YearsRed = 51008,
		AWMPhoenixStatTrack = 1051002,
		AWMGearStatTrack = 1051003,
		AWMScratchStatTrack = 1051004,
		AWMGenesisStatTrack = 1051007,
		M40Quake = 52001,
		M40Pro = 52002,
		M40Beagle = 52003,
		M40QuakeStatTrack = 1052001,
		M40BeagleStatTrack = 1052003,
		SM1014Facet = 62001,
		SM1014Pathfinder = 62002,
		SM1014Necromancer = 62003,
		SM1014NorthernCamouflage = 62004,
		SM1014Quake = 62005,
		SM1014Branches = 62006,
		SM1014PathfinderStatTrack = 1062002,
		SM1014NecromancerStatTrack = 1062003,
		M9BayonetBlueBlood = 71001,
		M9BayonetAncient = 71002,
		M9BayonetScratch = 71003,
		M9BayonetUniverse = 71004,
		M9ByonetDragonGlass = 71005,
		KarambitClaw = 72002,
		KarambitIceDragon = 72004,
		KarambitScratch = 72006,
		KarambitUniverse = 72007,
		jKommandoAncient = 73002,
		jKommandoReaper = 73003,
		jKommandoFloral = 73004,
		jKommandoLuxury = 73006,
		FnFAL_Leather = 44901,
		G22_Relic = 41101,
		KarambitGold = 72003,
		AWMSportV2 = 51006,
		USPGenesis = 12001,
		AKR_Worm = 44401,
		Butterfly_Legacy = 47502,
		Butterfly_DragonGlass = 47503,
		Butterfly_BlackWidow = 47504,
		Butterfly_Starfall = 47505,
		Deagle_Ace = 41502,
		Deagle_Ace_StatTrack = 1041502,
		FiveSeven_Venom = 41701,
		FiveSeven_Venom_StatTrack = 1041701,
		FiveSeven_Tactical = 41703,
		FiveSeven_Tactical_StatTrack = 1041703,
		FnFAL_AcidCarbon = 44902,
		FnFAL_Tactical = 44903,
		FnFAL_Tactical_StatTrack = 1044903,
		G22_Starfall = 41102,
		G22_Starfall_StatTrack = 1041102,
		M4_Lizard = 44601,
		M4_Lizard_StatTrack = 1044601,
		M4_Samurai = 44603,
		M4_Samurai_StatTrack = 1044603,
		M110_Cyber = 45301,
		M110_Cyber_StatTrack = 1045301,
		SM1014_Blaster = 45302,
		MP7_Thorn = 43401,
		MP7_Lich = 43402,
		MP7_Lich_StatTrack = 1043402,
		P90_Jungle = 43502,
		Tec9_Aurora = 41601,
		Tec9_Fable = 41605,
		Tec9_Fable_StatTrack = 1041605,
		UMP45_PixelV2 = 43201,
		UMP45_Cerberus = 43202,
		UMP45_Cerberus_StatTrack = 1043202,
		USP_Fiend = 41201,
		USP_Pisces = 41212,
		USP_Pisces_StatTrack = 1041212,
		FiveSeven_New2 = 51701,
		Tec9_New3 = 51601,
		AKR_New2 = 54401,
		M4_New2 = 54601,
		Butterfly_Commpetive = 57501,
		FlipKnife_New1 = 67701,
		FlipKnife_New2 = 67702,
		FlipKnife_New3 = 67703,
		FlipKnife_New4 = 67704,
		FlipKnife_New5 = 67705,
		AMW_New1 = 65101,
		AMW_New1_StatTrack = 1065101,
		G22_New1 = 61101,
		G22_New1_StatTrack = 1061101,
		M40_New1 = 65201,
		M40_New1_StatTrack = 1065201,
		M40_New2 = 65202,
		M40_New2_StatTrack = 1065202,
		MP7_New1 = 63401,
		MP7_New1_StatTrack = 1063401,
		SM1014_New1 = 66201,
		SM1014_New1_StatTrack = 1066201,
		Tec9_New1 = 61601,
		Tec9_New1_StatTrack = 1061601,
		USP_New1 = 61201,
		USP_New1_StatTrack = 1061201,
		Sticker_New1 = 1121,
		Sticker_New2 = 1122,
		Sticker_New3 = 1123,
		Sticker_New4 = 1124,
		Sticker_New5 = 1125,
		Sticker_New6 = 1126,
		Sticker_New7 = 1127,
		Sticker_New8 = 1128,
		Sticker_New9 = 1129,
		Sticker_New10 = 1130,
		Sticker_New11 = 1131,
		Sticker_New12 = 1132
	}
	public enum CollectionId
	{
		None,
		Assistance,
		Origin,
		Veteran2018,
		Furious,
		Nameless,
		Rival,
		Veteran2019,
		Event2Years,
		Fable,
		Competitive,
		Halloween_2019,
		NewYear2020
	}
	#endregion
	public static class InventoryHelper
	{
		public static BoltInventoryItemDefinitionDocument[] GetCaseSkinItemDefinitions(CollectionId collectionId)
		{
			return (from item in BoltGameDatabaseProvider.Instance.GetAllItemDefinitionsByType(0)
					where item.GetCollectionId() == collectionId && item.GetSkinValue() >= SkinValue.Rare
					select item).OrderBy((BoltInventoryItemDefinitionDocument item) => item, new SkinComparer()).ToArray();
		}
		public static SkinValue GetSkinValue(this BoltInventoryItemDefinitionDocument definition)
		{
			BsonValue result;
			if (definition.properties.TryGetValue("value", out result) && System.Enum.IsDefined(typeof(SkinValue), result.AsInt32))
			{
				return (SkinValue)result.AsInt32;
			}
			Logger.Error(string.Format("Definition {0}({1})  has invalid SkinValue", definition.displayName, definition.key));
			return SkinValue.None;
		}
		public static CollectionId GetCollectionId(this BoltInventoryItemDefinitionDocument definition)
		{
			if (definition.properties.TryGetValue("collection", out BsonValue value))
			{
				try
				{
					return (CollectionId)System.Enum.Parse(typeof(CollectionId), value.AsString, true);
				}
				catch (System.Exception message)
				{
					Logger.Error(message);
					return CollectionId.None;
				}
			}
			return CollectionId.None;
		}
		public static bool IsStattrack(this BoltInventoryItemDefinitionDocument definition)
		{
			if (definition.properties.TryGetValue("stattrack", out BsonValue value))
			{
				try
				{
					return value.AsBoolean;
				}
				catch (System.Exception message)
				{
					Logger.Error(message);
					return false;
				}
			}
			return false;
		}
	}
	public class InventoryRemoteService : RpcClass
	{
		public InventoryRemoteService(UserService user) : base(user) { }

		protected void GetInventoryItemDefinitions(BinaryValue[] values, string guid)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
				List<BoltInventoryItemDefinitionDocument> definitions = boltGame.GetAllItemDefinitionsByType(0);
				InventoryItemDefinition[] inventoryItemPropertyDefinitions = definitions.Select(a => a.GetInventoryItemDefinition()).ToArray();
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(InventoryItemDefinition[])).ToBytes(inventoryItemPropertyDefinitions) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}

		protected void GetInventoryItemPropertyDefinitions(BinaryValue[] values, string guid)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
				List<BoltInventoryItemPropertyDefinitionsDocument> definitions = boltGame.GetAllItemPropertyDefinitions();
				InventoryItemPropertyDefinitions[] inventoryItemPropertyDefinitions = definitions.Select(a => a.GetInventoryItemPropertyDefinitions()).ToArray();
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(InventoryItemPropertyDefinitions[])).ToBytes(inventoryItemPropertyDefinitions) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}

		protected void GetPlayerInventory(BinaryValue[] values, string guid)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
				PlayerInventoryDocument playerInventoryDocument = null;
				try
				{
					playerInventoryDocument = boltGame.GetPlayerInventoryDocument(ObjectId.Parse(Id));
				}
				catch (System.Exception)
				{
					boltGame.CreatePlayerInventory(ObjectId.Parse(Id));
					playerInventoryDocument = boltGame.GetPlayerInventoryDocument(ObjectId.Parse(Id));
				}
				PlayerInventory playerInventory = playerInventoryDocument.GetPlayerInventoryProto();
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(PlayerInventory)).ToBytes(playerInventory) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}
		protected void GetPlayerInventory(string playerId, int[] itemDefinitionIds, string guid)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGame = BoltGameDatabaseProvider.Instance;
				PlayerInventoryDocument playerInventoryDocument = boltGame.GetPlayerInventoryDocument(ObjectId.Parse(playerId));
				InventoryItem[] items = playerInventoryDocument.GetInventoryItemsProto(itemDefinitionIds);
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(InventoryItem[])).ToBytes(items) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}
		protected void ExchangeInventoryItems(RpcRequest request)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
				string recipeCode = (string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]);
				int[] items = (int[])new FromByteMethod(typeof(int[])).FromBytes(request.Params[2]);
				RandomGenerator randomGenerator = new RandomGenerator();
				switch (recipeCode)
				{

					case "RECIPE_301":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Rare, 53);
							randomGenerator.AddDropChance(SkinValue.Epic, 30);
							randomGenerator.AddDropChance(SkinValue.Legendary, 15);
							randomGenerator.AddDropChance(SkinValue.Arcane, 2);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomItem(CollectionId.Origin);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_302":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Rare, 53);
							randomGenerator.AddDropChance(SkinValue.Epic, 30);
							randomGenerator.AddDropChance(SkinValue.Legendary, 15);
							randomGenerator.AddDropChance(SkinValue.Arcane, 2);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomItem(CollectionId.Furious);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_303":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Rare, 53);
							randomGenerator.AddDropChance(SkinValue.Epic, 30);
							randomGenerator.AddDropChance(SkinValue.Legendary, 15);
							randomGenerator.AddDropChance(SkinValue.Arcane, 2);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomItem(CollectionId.Rival);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_304":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Rare, 53);
							randomGenerator.AddDropChance(SkinValue.Epic, 30);
							randomGenerator.AddDropChance(SkinValue.Legendary, 15);
							randomGenerator.AddDropChance(SkinValue.Arcane, 2);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomItem(CollectionId.Fable);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_401":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Common, 56.78);
							randomGenerator.AddDropChance(SkinValue.Uncommon, 37.85);
							randomGenerator.AddDropChance(SkinValue.Rare, 3.79);
							randomGenerator.AddDropChance(SkinValue.Epic, 1.42);
							randomGenerator.AddDropChance(SkinValue.Legendary, 0.14);
							randomGenerator.AddDropChance(SkinValue.Arcane, 0.02);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomBoxItem(CollectionId.Origin);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_402":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Common, 56.78);
							randomGenerator.AddDropChance(SkinValue.Uncommon, 37.85);
							randomGenerator.AddDropChance(SkinValue.Rare, 3.79);
							randomGenerator.AddDropChance(SkinValue.Epic, 1.42);
							randomGenerator.AddDropChance(SkinValue.Legendary, 0.14);
							randomGenerator.AddDropChance(SkinValue.Arcane, 0.02);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomBoxItem(CollectionId.Furious);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_403":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Common, 56.78);
							randomGenerator.AddDropChance(SkinValue.Uncommon, 37.85);
							randomGenerator.AddDropChance(SkinValue.Rare, 3.79);
							randomGenerator.AddDropChance(SkinValue.Epic, 1.42);
							randomGenerator.AddDropChance(SkinValue.Legendary, 0.14);
							randomGenerator.AddDropChance(SkinValue.Arcane, 0.02);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomBoxItem(CollectionId.Rival);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_404":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Common, 56.78);
							randomGenerator.AddDropChance(SkinValue.Uncommon, 37.85);
							randomGenerator.AddDropChance(SkinValue.Rare, 3.79);
							randomGenerator.AddDropChance(SkinValue.Epic, 1.42);
							randomGenerator.AddDropChance(SkinValue.Legendary, 0.14);
							randomGenerator.AddDropChance(SkinValue.Arcane, 0.02);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							ExchangeResult exchangeResult = new ExchangeResult();
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomBoxItem(CollectionId.Fable);
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_701":
						{
							PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							randomGenerator.AddDropChance(SkinValue.Rare, 82.3);
							randomGenerator.AddDropChance(SkinValue.Epic, 15.4);
							randomGenerator.AddDropChance(SkinValue.Legendary, 2.1);
							randomGenerator.AddDropChance(SkinValue.Arcane, 0.2);
							int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							BoltInventoryItem boltInventoryItem = randomGenerator.GetRandomItem(CollectionId.Halloween_2019);
							ExchangeResult exchangeResult = new ExchangeResult();
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							Async(() =>
							{
								boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
								boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							});
							_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult) } });
							return;
						}
					case "RECIPE_OPEN_GIFT_501":
						{
							var inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));

							var giftBoxProperties = boltGameDatabaseProvider.GetInventoryItemDefinition(501, 1)?.properties;
							var containsProperty = giftBoxProperties?.FirstOrDefault(p => p.Name == "contains").Value.AsString;
							var valuesProperty = giftBoxProperties?.FirstOrDefault(p => p.Name == "values").Value.AsString;

							if (containsProperty != null && valuesProperty != null)
							{
								var containsArray = containsProperty.Split(',').Select(int.Parse).ToArray();
								var valuesArray = valuesProperty.Split(',').Select(int.Parse).ToArray();

								for (var i = 0; i < Math.Min(containsArray.Length, valuesArray.Length); i++)
								{
									randomGenerator.AddGiftBox2018DropChance((InventoryId)containsArray[i], valuesArray[i]);
								}
							}
							var nextId = Convert.ToInt32(inventoryDocument.InventoryItems
								.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							var exchangeResult = new ExchangeResult();
							var boltInventoryItem = randomGenerator.GetRandomGiftBoxItem();
							exchangeResult.InventoryItems.Add(boltInventoryItem.ToInventory(nextId));
							boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), items[0]);
							boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem,
								nextId);
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_DROP_IN_GAME":
						{
							var inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));
							var nextId = Convert.ToInt32(inventoryDocument.InventoryItems
								.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							randomGenerator.ClearCurrencyLuckChances();

							randomGenerator.AddCaseAndChance(InventoryId.Halloween2019StickersPack, 15);
							randomGenerator.AddCaseAndChance(InventoryId.FableCase, 5);
							randomGenerator.AddCaseAndChance(InventoryId.FuriousCase, 5);
							randomGenerator.AddCaseAndChance(InventoryId.OriginCase, 5);
							randomGenerator.AddCaseAndChance(InventoryId.RivalCase, 5);
							randomGenerator.AddBoxAndChance(InventoryId.FableBox, 10);
							randomGenerator.AddBoxAndChance(InventoryId.FuriousBox, 10);
							randomGenerator.AddBoxAndChance(InventoryId.OriginBox, 10);
							randomGenerator.AddBoxAndChance(InventoryId.RivalBox, 10);

							var credits = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 5, CurrencyId = 102 }, 20},
							{ new CurrencyAmount() { Value = 8, CurrencyId = 102 }, 15},
							{ new CurrencyAmount() { Value = 10, CurrencyId = 102 }, 10},
							{ new CurrencyAmount() { Value = 25, CurrencyId = 102 }, 10},
							{ new CurrencyAmount() { Value = 50, CurrencyId = 102 }, 5},
							{ new CurrencyAmount() { Value = 100, CurrencyId = 102 }, 2.5},
							{ new CurrencyAmount() { Value = 150, CurrencyId = 102 }, 1}
						};

							foreach (var kvp in credits)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							var gold = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 5, CurrencyId = 101 }, 15},
							{ new CurrencyAmount() { Value = 8, CurrencyId = 101 }, 10},
							{ new CurrencyAmount() { Value = 10, CurrencyId = 101 }, 5},
							{ new CurrencyAmount() { Value = 25, CurrencyId = 101 }, 3},
							{ new CurrencyAmount() { Value = 50, CurrencyId = 101 }, 1.25},
							{ new CurrencyAmount() { Value = 100, CurrencyId = 101 }, 0.7},
							{ new CurrencyAmount() { Value = 150, CurrencyId = 101 }, 0.2},
							{ new CurrencyAmount() { Value = 500, CurrencyId = 101 }, 0.08},
							{ new CurrencyAmount() { Value = 1500, CurrencyId = 101 }, 0.02}
						};

							foreach (var kvp in gold)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							var exchangeResult = new ExchangeResult();
							var result = randomGenerator.GetRandomDropInGame(false);
							if (result.Item2.Length > 0)
							{
								foreach (var item in result.Item2)
								{
									boltGameDatabaseProvider.CurrencyPlusValue(ObjectId.Parse(Id), item.CurrencyId, item.Value);

									exchangeResult.Currencies.Add(item);
								}
							}
							if (result.Item1.Length > 0)
							{
								foreach (var item in result.Item1)
								{
									exchangeResult.InventoryItems.Add(item.ToInventory(nextId));
									boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), item,
										nextId);
								}
							}
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_DROP_IN_GAME_PRO":
						{
							var inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));
							var nextId = Convert.ToInt32(inventoryDocument.InventoryItems
								.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							randomGenerator.ClearCurrencyLuckChances();

							randomGenerator.AddCaseAndChance(InventoryId.Halloween2019StickersPack, 15);
							randomGenerator.AddCaseAndChance(InventoryId.FableCase, 5);
							randomGenerator.AddCaseAndChance(InventoryId.FuriousCase, 5);
							randomGenerator.AddCaseAndChance(InventoryId.OriginCase, 5);
							randomGenerator.AddCaseAndChance(InventoryId.RivalCase, 5);
							randomGenerator.AddBoxAndChance(InventoryId.FableBox, 10);
							randomGenerator.AddBoxAndChance(InventoryId.FuriousBox, 10);
							randomGenerator.AddBoxAndChance(InventoryId.OriginBox, 10);
							randomGenerator.AddBoxAndChance(InventoryId.RivalBox, 10);

							var credits = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 5, CurrencyId = 102 }, 20.3},
							{ new CurrencyAmount() { Value = 8, CurrencyId = 102 }, 17.47},
							{ new CurrencyAmount() { Value = 10, CurrencyId = 102 }, 12.46},
							{ new CurrencyAmount() { Value = 25, CurrencyId = 102 }, 6.74},
							{ new CurrencyAmount() { Value = 50, CurrencyId = 102 }, 1.94},
							{ new CurrencyAmount() { Value = 100, CurrencyId = 102 }, 1},
							{ new CurrencyAmount() { Value = 150, CurrencyId = 102 }, 0.5}
						};

							foreach (var kvp in credits)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							var gold = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 5, CurrencyId = 102 }, 15.7},
							{ new CurrencyAmount() { Value = 8, CurrencyId = 102 }, 10.12},
							{ new CurrencyAmount() { Value = 10, CurrencyId = 102 }, 6.23},
							{ new CurrencyAmount() { Value = 25, CurrencyId = 102 }, 4.37},
							{ new CurrencyAmount() { Value = 50, CurrencyId = 102 }, 0.97},
							{ new CurrencyAmount() { Value = 100, CurrencyId = 102 }, 0.56},
							{ new CurrencyAmount() { Value = 150, CurrencyId = 102 }, 0.24},
							{ new CurrencyAmount() { Value = 500, CurrencyId = 102 }, 0.15},
							{ new CurrencyAmount() { Value = 1500, CurrencyId = 102 }, 0.1}
						};

							foreach (var kvp in gold)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							var defs = boltGameDatabaseProvider.GetAllItemDefinitionsByType(0).ToArray();
							var filtered = defs.Where(x => x.properties.Contains("match_drop")
														   && x.properties["match_drop"].AsBoolean);
							foreach (var def in filtered)
							{
								if (!def.properties.Contains("collection")) continue;
								switch (def.properties["collection"].AsString)
								{
									case "nameless":
										randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 2);
										break;
								}
								if (def.properties.Contains("value"))
								{
									switch (def.properties["value"].AsInt32)
									{
										case 3:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 35);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 50);
											}
											break;
										case 4:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 25);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 30);
											}
											break;
										case 5:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 15);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 20);
											}
											break;
										case 6:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 5);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 10);
											}
											break;
									}
								}
							}

							var exchangeResult = new ExchangeResult();
							var result = randomGenerator.GetRandomDropInGame(true);
							if (result.Item2.Length > 0)
							{
								foreach (var item in result.Item2)
								{
									boltGameDatabaseProvider.CurrencyPlusValue(ObjectId.Parse(Id), item.CurrencyId, item.Value);

									exchangeResult.Currencies.Add(item);
								}
							}
							if (result.Item1.Length > 0)
							{
								foreach (var item in result.Item1)
								{
									exchangeResult.InventoryItems.Add(item.ToInventory(nextId));
									boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), item,
										nextId);
								}
							}
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_DROP_ON_LVL":
						{
							var defs = boltGameDatabaseProvider.GetAllItemDefinitionsByType(0).ToArray();
							var filtered = defs.Where(x => x.properties.Contains("match_drop")
														   && x.properties["match_drop"].AsBoolean);
							foreach (var def in filtered)
							{
								if (!def.properties.Contains("collection")) continue;
								switch (def.properties["collection"].AsString)
								{
									case "nameless":
										randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 0.01);
										break;
								}
								if (def.properties.Contains("value"))
								{
									switch (def.properties["value"].AsInt32)
									{
										case 3:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 35);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 50);
											}
											break;
										case 4:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 25);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 30);
											}
											break;
										case 5:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 15);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 20);
											}
											break;
										case 6:
											if (def.properties.Contains("stattrack"))
											{
												if (def.properties["stattrack"].AsBoolean)
												{
													randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 5);
												}
												break;
											}
											if (def.properties["collection"].AsString != "nameless")
											{
												randomGenerator.AddSkinsInGameChance((InventoryId)def.key, 10);
											}
											break;
									}
								}
							}
							var inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));
							randomGenerator.ClearCurrencyLuckChances();
							var gold = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 50, CurrencyId = 102 }, 25},
							{ new CurrencyAmount() { Value = 80, CurrencyId = 102 }, 20},
							{ new CurrencyAmount() { Value = 100, CurrencyId = 102 }, 15},
							{ new CurrencyAmount() { Value = 250, CurrencyId = 102 }, 12.5},
							{ new CurrencyAmount() { Value = 500, CurrencyId = 102 }, 10},
							{ new CurrencyAmount() { Value = 1000, CurrencyId = 102 }, 8},
							{ new CurrencyAmount() { Value = 1500, CurrencyId = 102 }, 5},
							{ new CurrencyAmount() { Value = 5000, CurrencyId = 102 }, 3},
							{ new CurrencyAmount() { Value = 15000, CurrencyId = 102 }, 1.5}
						};

							foreach (var kvp in gold)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							randomGenerator.AddCaseAndChance(InventoryId.Halloween2019StickersPack, 15);
							randomGenerator.AddCaseAndChance(InventoryId.FableCase, 10);
							randomGenerator.AddCaseAndChance(InventoryId.FuriousCase, 10);
							randomGenerator.AddCaseAndChance(InventoryId.OriginCase, 10);
							randomGenerator.AddCaseAndChance(InventoryId.RivalCase, 10);
							randomGenerator.AddBoxAndChance(InventoryId.FableBox, 15);
							randomGenerator.AddBoxAndChance(InventoryId.FuriousBox, 15);
							randomGenerator.AddBoxAndChance(InventoryId.OriginBox, 15);
							randomGenerator.AddBoxAndChance(InventoryId.RivalBox, 15);

							var nextId = Convert.ToInt32(inventoryDocument.InventoryItems
								.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
							var exchangeResult = new ExchangeResult();
							var result = randomGenerator.GetRandomDropInGame(true);
							if (result.Item2.Length > 0)
							{
								foreach (var item in result.Item2)
								{
									boltGameDatabaseProvider.CurrencyPlusValue(ObjectId.Parse(Id), item.CurrencyId, item.Value);

									exchangeResult.Currencies.Add(item);
								}
							}
							if (result.Item1.Length > 0)
							{
								foreach (var item in result.Item1)
								{
									exchangeResult.InventoryItems.Add(item.ToInventory(nextId));
									boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), item,
										nextId);
								}
							}
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_DROP_ON_BONUS":
						{
							var exchangeResult = new ExchangeResult();
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_GOOD_GAME_1":
						{
							var gold = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 50, CurrencyId = 101 }, 28.78},
							{ new CurrencyAmount() { Value = 100, CurrencyId = 101 }, 19.85},
							{ new CurrencyAmount() { Value = 150, CurrencyId = 101 }, 17.79},
							{ new CurrencyAmount() { Value = 75, CurrencyId = 102 }, 13.42},
							{ new CurrencyAmount() { Value = 125, CurrencyId = 102 }, 11.14},
							{ new CurrencyAmount() { Value = 190, CurrencyId = 102 }, 9.02}
						};
							foreach (var kvp in gold)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}
							var exchangeResult = new ExchangeResult();
							var currencies = randomGenerator.GetRandomCurrenciesDrop();
							if (currencies != null)
							{
								foreach (var item in currencies)
								{
									boltGameDatabaseProvider.CurrencyPlusValue(ObjectId.Parse(Id), item.CurrencyId, item.Value);

									exchangeResult.Currencies.Add(item);
								}
							}
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_GOOD_GAME_2":
						{
							var gold = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 50, CurrencyId = 101 }, 41.78 },
							{ new CurrencyAmount() { Value = 100, CurrencyId = 101 }, 25.85 },
							{ new CurrencyAmount() { Value = 150, CurrencyId = 101 }, 14.79 },
							{ new CurrencyAmount() { Value = 75, CurrencyId = 102 }, 9.42 },
							{ new CurrencyAmount() { Value = 125, CurrencyId = 102 }, 5.14 },
							{ new CurrencyAmount() { Value = 190, CurrencyId = 102 }, 3.02 }
						};
							foreach (var kvp in gold)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							var exchangeResult = new ExchangeResult();
							var currencies = randomGenerator.GetRandomCurrenciesDrop();
							if (currencies != null)
							{
								foreach (var item in currencies)
								{
									boltGameDatabaseProvider.CurrencyPlusValue(ObjectId.Parse(Id), item.CurrencyId, item.Value);

									exchangeResult.Currencies.Add(item);
								}
							}
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
					case "RECIPE_GOOD_GAME_3":
						{
							var gold = new Dictionary<CurrencyAmount, double>()
						{
							{ new CurrencyAmount() { Value = 50, CurrencyId = 101 }, 49.28 },
							{ new CurrencyAmount() { Value = 100, CurrencyId = 101 }, 33.35 },
							{ new CurrencyAmount() { Value = 150, CurrencyId = 101 }, 8.79 },
							{ new CurrencyAmount() { Value = 75, CurrencyId = 102 }, 4.42 },
							{ new CurrencyAmount() { Value = 125, CurrencyId = 102 }, 3.14 },
							{ new CurrencyAmount() { Value = 190, CurrencyId = 102 }, 1.02 }
						};
							foreach (var kvp in gold)
							{
								randomGenerator.AddCurrencyLuckChance(kvp.Key, kvp.Value);
							}

							var exchangeResult = new ExchangeResult();
							var currencies = randomGenerator.GetRandomCurrenciesDrop();
							if (currencies != null)
							{
								foreach (var item in currencies)
								{
									boltGameDatabaseProvider.CurrencyPlusValue(ObjectId.Parse(Id), item.CurrencyId, item.Value);

									exchangeResult.Currencies.Add(item);
								}
							}
							_user.SendResponce(new ResponseMessage
							{
								RpcResponse = new RpcResponse
								{
									Id = request.Id,
									Return = new ToByteMethod(typeof(ExchangeResult)).ToBytes(exchangeResult)
								}
							});
							return;
						}
				}
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}
		protected void BuyInventoryItem(RpcRequest request)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
				int itemId = (int)new FromByteMethod(typeof(int)).FromBytes(request.Params[0]);
				int quanity = (int)new FromByteMethod(typeof(int)).FromBytes(request.Params[1]);
				int currencyId = (int)new FromByteMethod(typeof(int)).FromBytes(request.Params[2]);
				bool toManyItems = (bool)new FromByteMethod(typeof(bool)).FromBytes(request.Params[3]);
				BoltInventoryItemDefinitionDocument boltInventoryItemDefinitionDocument = boltGameDatabaseProvider.GetInventoryItemDefinition(itemId, 1);
				double minusValue = boltInventoryItemDefinitionDocument.buyPrice[0].AsBsonDocument["value"].AsInt32 * quanity;
				boltGameDatabaseProvider.CurrencyMinusValue(ObjectId.Parse(Id), currencyId, minusValue);
				PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));
				List<InventoryItem> inventoryItems = new List<InventoryItem>();
				for (int x = 0; x < quanity; x++)
				{
					int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + (x + 1);
					BoltInventoryItem boltInventoryItem = new BoltInventoryItem { itemDefinitionId = itemId, date = (BsonDateTime)DateTime.Now, flags = 0, quantity = 1 };
					boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), boltInventoryItem, nextId);
					inventoryItems.Add(boltInventoryItem.ToInventory(nextId));
				}
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new ToByteMethod(typeof(InventoryItem[])).ToBytes(inventoryItems.ToArray()) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}
		protected void SetInventoryItemFlags(RpcRequest request)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
				ItemFlags itemFlags = (ItemFlags)new FromByteMethod(typeof(ItemFlags)).FromBytes(request.Params[0]);
				foreach (KeyValuePair<int, int> keyValuePair in itemFlags.Flags) boltGameDatabaseProvider.SetItemFlag(ObjectId.Parse(Id), keyValuePair.Key, keyValuePair.Value);
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new BinaryValue { IsNull = true } } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}
		protected void SetInventoryItemsProperties(RpcRequest request)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
				InventoryItemProperties[] inventoryItemProperties = (InventoryItemProperties[])new FromByteMethod(typeof(InventoryItemProperties[])).FromBytes(request.Params[0]);
				foreach (InventoryItemProperties a in inventoryItemProperties) boltGameDatabaseProvider.SetItemProperties(ObjectId.Parse(Id), a.Id, a.Properties.Select(s => new BoltInventoryItemProperty { Name = s.Key, Type = (BoltInventoryItemProperty.PropertyType)s.Value.Type, Value = s.Value.IntValue.ToString() }).ToArray());
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Return = new BinaryValue { IsNull = true } } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}

		protected void ApplyInventoryItem(int? consumedItemId, int? appliedItemId, string appliedPropertyName, bool IsRemovable, string guid)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
				PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));
				int definitionId = inventoryDocument.InventoryItems.GetElement(consumedItemId.ToString()).ToBoltInventory().itemDefinitionId;
				BoltInventoryItem appliedItem = inventoryDocument.InventoryItems.GetElement(appliedItemId.ToString()).ToBoltInventory();
				int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
				appliedItem.Properties.Add(new BoltInventoryItemProperty { Name = appliedPropertyName, Type = BoltInventoryItemProperty.PropertyType.Int, Value = definitionId.ToString() });
				Async(() =>
				{
					boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), appliedItemId.Value);
					boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), consumedItemId.Value);
					boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), appliedItem, nextId);
				});
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(InventoryItem)).ToBytes(appliedItem.ToInventory(nextId)) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}

		protected void RemoveInventoryItemProperty(int? itemId, string propertyName, string guid)
		{
			if (StaticClasses.Users.TryGetValue(_user.TcpClient, out string Id))
			{
				BoltGameDatabaseProvider boltGameDatabaseProvider = BoltGameDatabaseProvider.Instance;
				PlayerInventoryDocument inventoryDocument = boltGameDatabaseProvider.GetPlayerInventoryDocument(ObjectId.Parse(Id));
				BoltInventoryItem appliedItem = inventoryDocument.InventoryItems.GetElement(itemId.ToString()).ToBoltInventory();
				appliedItem.Properties.RemoveAll(a => a.Name == propertyName);
				int nextId = Convert.ToInt32(inventoryDocument.InventoryItems.GetElement(inventoryDocument.InventoryItems.ElementCount - 1).Name) + 1;
				Async(() =>
				{
					boltGameDatabaseProvider.RemoveItemToPlayerInventoryDocument(ObjectId.Parse(Id), itemId.Value);
					boltGameDatabaseProvider.AddItemToPlayerInventoryDocument(ObjectId.Parse(Id), appliedItem, nextId);
				});
				_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Return = new ToByteMethod(typeof(InventoryItem)).ToBytes(appliedItem.ToInventory(nextId)) } });
				return;
			}
			_user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = guid, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 401 } } });
		}

		public override void Invoke(RpcRequest request)
		{
			if (request.MethodName == "getPlayerInventory") GetPlayerInventory(request.Params.ToArray(), request.Id);
			else if (request.MethodName == "getInventoryItemPropertyDefinitions") GetInventoryItemPropertyDefinitions(request.Params.ToArray(), request.Id);
			else if (request.MethodName == "getInventoryItemDefinitions") GetInventoryItemDefinitions(request.Params.ToArray(), request.Id);
			else if (request.MethodName == "exchangeInventoryItems") ExchangeInventoryItems(request);
			else if (request.MethodName == "buyInventoryItem") BuyInventoryItem(request);
			else if (request.MethodName == "setInventoryItemFlags") SetInventoryItemFlags(request);
			else if (request.MethodName == "setInventoryItemsProperties") SetInventoryItemsProperties(request);
			else if (request.MethodName == "applyInventoryItem") ApplyInventoryItem((int?)new FromByteMethod(typeof(int?)).FromBytes(request.Params[0]), (int?)new FromByteMethod(typeof(int?)).FromBytes(request.Params[1]), (string)new FromByteMethod(typeof(string)).FromBytes(request.Params[2]), (bool)new FromByteMethod(typeof(bool)).FromBytes(request.Params[3]), request.Id);
			else if (request.MethodName == "removeInventoryItemProperty") RemoveInventoryItemProperty((int?)new FromByteMethod(typeof(int?)).FromBytes(request.Params[0]), (string)new FromByteMethod(typeof(string)).FromBytes(request.Params[1]), request.Id);
			else if (request.MethodName == "getOtherPlayerItems") GetPlayerInventory((string)new FromByteMethod(typeof(string)).FromBytes(request.Params[0]), (int[])new FromByteMethod(typeof(int[])).FromBytes(request.Params[1]), request.Id);
			else _user.SendResponce(new ResponseMessage { RpcResponse = new RpcResponse { Id = request.Id, Exception = new Axlebolt.RpcSupport.Protobuf.Exception { Id = BitConverter.ToInt64(Guid.NewGuid().ToByteArray(), 8), Code = 404 } } });
		}
	}
}
