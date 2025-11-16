using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using StandRiseServer.MongoDB;
using MongoDB.Bson;
using StandRiseServer.MongoDB.Game;

namespace Telegram.Bot.Services;

public class UpdateHandler : IUpdateHandler
{
    private readonly ITelegramBotClient _botClient;
    private readonly ILogger<UpdateHandler> _logger;

    public UpdateHandler(ITelegramBotClient botClient, ILogger<UpdateHandler> logger)
    {
        _botClient = botClient;
        _logger = logger;
    }

    public async Task HandleUpdateAsync(ITelegramBotClient _, Update update, CancellationToken cancellationToken)
    {
        var handler = update switch
        {
            { Message: { } message }                       => BotOnMessageReceived(message, cancellationToken),
            { EditedMessage: { } message }                 => BotOnMessageReceived(message, cancellationToken),
            _                                              => UnknownUpdateHandlerAsync(update, cancellationToken)
        };

        await handler;
    }

    private async Task BotOnMessageReceived(Message message, CancellationToken cancellationToken)
    {
        if (message.Text is not { } messageText)
            return;

        var action = messageText.Split(' ')[0] switch {
            "/additem" => AddItem(_botClient, message, cancellationToken),
            "/con" => Conpensate(_botClient, message, cancellationToken),
            "/start" => Greet(_botClient, message, cancellationToken),
            "/help" => Usage(_botClient, message, cancellationToken),
            "/ban" => BanPlayer(_botClient, message, cancellationToken),
            "/unban" => UnbanPlayer(_botClient, message, cancellationToken),
            "/cuid" => ChangeID(_botClient, message, cancellationToken),
            "/cserver" => CServer(_botClient, message, cancellationToken),
            "/chash" => CHash(_botClient, message, cancellationToken),
            "/csign" => CSign(_botClient, message, cancellationToken)
        };
        Message sentMessage = await action;

        async Task<Message> Greet(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is available for you!..\nCommand -> /help for usages!"),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> AddItem(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/additem ", "");
                uid = uid.Replace(" ", "");

                var BoltMain = BoltMainDatabaseProvider.Instance;
                var BoltGame = BoltGameDatabaseProvider.Instance;

                var game_id = uid.Substring(0, uid.IndexOf("-"));
                var skin_id = uid.Substring(uid.IndexOf("-") + 1);

                var inventoryItem = new BoltInventoryItem
                {
                    itemDefinitionId = int.Parse(skin_id),
                    quantity = 1,
                    flags = 0,
                    date = new BsonDateTime(DateTime.Now),
                    Properties = Array.Empty<BoltInventoryItemProperty>().ToList()
                };

                BoltGame.AddItemToPlayerInventoryC(BoltMain.FindObjectId(game_id), inventoryItem, new Random().Next(124891123, 1238143198));

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Added " + skin_id + " to " + game_id),
                    cancellationToken: cancellationToken);
            } else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> Conpensate(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/con ", "");
                uid = uid.Replace(" ", "");

                for (int i = 0; i < 24; i++)
                {
                    var inventoryItem = new BoltInventoryItem
                    {
                        itemDefinitionId = 304,
                        quantity = 1,
                        flags = 0,
                        date = new BsonDateTime(DateTime.Now),
                        Properties = Array.Empty<BoltInventoryItemProperty>().ToList()
                    };
                    BoltGameDatabaseProvider.Instance.AddItemToPlayerInventoryC(BoltMainDatabaseProvider.Instance.FindObjectId(uid), inventoryItem, new Random().Next(124891123, 1238143198));
                }

                for (int i = 0; i < 14; i++)
                {
                    var inventoryItem = new BoltInventoryItem
                    {
                        itemDefinitionId = 701,
                        quantity = 1,
                        flags = 0,
                        date = new BsonDateTime(DateTime.Now),
                        Properties = Array.Empty<BoltInventoryItemProperty>().ToList()
                    };
                    BoltGameDatabaseProvider.Instance.AddItemToPlayerInventoryC(BoltMainDatabaseProvider.Instance.FindObjectId(uid), inventoryItem, new Random().Next(124891123, 1238143198));
                }

                int[] skins = { 71004, 72006, 73006, 44901, 41101, 51006, 12001, 47502, 44002, 34004 };

                for (int i = 0; i < skins.Length; i++)
                {
                    var inventoryItem = new BoltInventoryItem
                    {
                        itemDefinitionId = skins[i],
                        quantity = 1,
                        flags = 0,
                        date = new BsonDateTime(DateTime.Now),
                        Properties = Array.Empty<BoltInventoryItemProperty>().ToList()
                    };
                    BoltGameDatabaseProvider.Instance.AddItemToPlayerInventoryC(BoltMainDatabaseProvider.Instance.FindObjectId(uid), inventoryItem, new Random().Next(124891123, 1238143198));
                }

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("_id: " + BoltMainDatabaseProvider.Instance.FindObjectId(uid) + "\nuid: " + uid),
                    cancellationToken: cancellationToken);
            } else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> BanPlayer(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/ban ", "");
                uid = uid.Replace(" ", "");

                var BoltMain = BoltMainDatabaseProvider.Instance;

                BoltMain.BanPlayer(BoltMain.FindObjectId(uid), "MANUAL", 1000);

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Banned!\n_id: " + BoltMain.FindObjectId(uid) + "\nuid: " + uid),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> UnbanPlayer(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/unban ", "");
                uid = uid.Replace(" ", "");

                var BoltMain = BoltMainDatabaseProvider.Instance;
                var BoltGame = BoltGameDatabaseProvider.Instance;

                BoltMain.UnbanPlayer(BoltMain.FindObjectId(uid));

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Unbanned!\n_id: " + BoltMain.FindObjectId(uid) + "\nuid: " + uid),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> ChangeID(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/cuid ", "");
                uid = uid.Replace(" ", "");

                var game_id = uid.Substring(0, uid.IndexOf("-"));
                var new_id = uid.Substring(uid.IndexOf("-") + 1);

                var BoltMain = BoltMainDatabaseProvider.Instance;

                BoltMain.ChangeId(BoltMain.FindObjectId(game_id), new_id);

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Changed ID!\n_id: " + BoltMain.FindObjectId(new_id) + "\nuid: " + game_id + "\nnew_uid: " + new_id),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> CServer(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/cserver ", "");
                uid = uid.Replace(" ", "");

                var BoltMain = BoltMainDatabaseProvider.Instance;

                BoltMain.ServerM(uid);

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Changed Server List!\ncontent: " + uid),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> CHash(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/chash ", "");
                uid = uid.Replace(" ", "");

                var game_ver = uid.Substring(0, uid.IndexOf("-"));
                var hash = uid.Substring(uid.IndexOf("-") + 1);

                var BoltMain = BoltMainDatabaseProvider.Instance;

                BoltMain.HashM(game_ver, hash);

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Changed Hash!\nversion: " + game_ver + "\ncontent: " + hash),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        async Task<Message> CSign(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            await botClient.SendChatActionAsync(
                chatId: message.Chat.Id,
                chatAction: ChatAction.Typing,
                cancellationToken: cancellationToken);
            if (message.Chat.Id == 2005092700 || message.Chat.Id == 1637036876)
            {
                var uid = message.Text.Replace("/csign ", "");
                uid = uid.Replace(" ", "");

                var game_ver = uid.Substring(0, uid.IndexOf("-"));
                var signature = uid.Substring(uid.IndexOf("-") + 1);

                var BoltMain = BoltMainDatabaseProvider.Instance;

                BoltMain.SignM(game_ver, signature);

                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Changed Signature!\nversion: " + game_ver + "\ncontent: " + signature),
                    cancellationToken: cancellationToken);
            }
            else
            {
                return await botClient.SendTextMessageAsync(
                    chatId: message.Chat.Id,
                    text: ("Bolt Protobuf is not available for you!.."),
                    cancellationToken: cancellationToken);
            }
        }

        static async Task<Message> Usage(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
        {
            const string usage = "Usage:\n" +
                                 "/start -> start the bot\n" +
                                 "/additem [uid]-[skinid] -> add item in inventory\n" +
                                 "/con [uid] -> conpensate customer if payment fails\n" +
                                 "/ban [uid] -> ban player\n" +
                                 "/unban [uid] -> unban player\n" +
                                 "/cuid [uid]-[new_uid] -> change player uid\n" +
                                 "/cserver [json] -> change server list (dev only!)\n" +
                                 "/chash [game_ver]-[new_hash] -> change game hash (dev only!)\n" +
                                 "/csign [game_ver]-[new_sign] -> change game signature (dev only!)\n";

            return await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: usage,
                replyMarkup: new ReplyKeyboardRemove(),
                cancellationToken: cancellationToken);
        }
    }

    private Task UnknownUpdateHandlerAsync(Update update, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
