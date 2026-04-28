// See https://aka.ms/new-console-template for more information
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
//using System.Text.Json;
using Newtonsoft.Json;
using System.Text;
using TelegramBot;

string botToken = "8097961735:AAFJ1QU1s_FYWd26xBWXyQJdUpAJz-NqwTE";
using CancellationTokenSource cts = new();
CancellationToken token = cts.Token;
var botWeather = new TelegramBotClient(botToken);
await botWeather.DeleteWebhookAsync();
var botUser = await botWeather.GetMe();
botWeather.StartReceiving(
    updateHandler: HandleUpdateAsync,
    errorHandler: HandlePollingErrorAsync,
    cancellationToken: token
);

Console.OutputEncoding = Encoding.UTF8;
Console.WriteLine($"Бот {botUser.Username} запущено");
Console.WriteLine("Натисніть Enter для завершення роботи.");
Console.ReadLine();
cts.Cancel();

async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
{
    try
    {
        if (update.Message is { } message)
        {
            switch (message.Type)
            {
                case MessageType.Text:
                    await HandleTextMessage(botClient, message, cancellationToken);
                    break;

                case MessageType.Location:
                    await HandleLocationMessage(botClient, message, cancellationToken);
                    break;
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Помилка в обробці оновлення: {ex.Message}");
    }
}

async Task HandleTextMessage(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
{
    switch (message.Text!.ToLower())
    {
        case "/start":
            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: "Привіт! Я бот для отримання прогнозу погоди.\n" +
                      "Надішліть своє розташування:\n" +
                      "/weather - отримати прогноз погоди\n" +
                      "/help - допомога.",
                cancellationToken: cancellationToken
            );
            break;

        case "/weather":
            ReplyKeyboardMarkup keyboardMarkup = new(
                KeyboardButton.WithRequestLocation("Надіслати розташування"))
            {
                ResizeKeyboard = true
            };
            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: "Надішліть свої геодані для отримання прогнозу погоди.",
                replyMarkup: keyboardMarkup,
                cancellationToken: cancellationToken
            );
            break;

        case "/help":
            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: "Я бот для отримання прогнозу погоди за вашим розташуванням.\n" +
                      "Використовуйте команду /weather, щоб почати.",
                cancellationToken: cancellationToken
            );
            break;

        default:
            await botClient.SendTextMessageAsync(
                chatId: message.Chat.Id,
                text: "Невідома команда. Спробуйте /start або /help.",
                cancellationToken: cancellationToken
            );
            break;
    }
}

async Task HandleLocationMessage(ITelegramBotClient botClient, Message message, CancellationToken cancellationToken)
{
    if (message.Location is null)
        return;

    string weatherData = await GetWeatherForecast(message.Location.Latitude, message.Location.Longitude);
    await botClient.SendTextMessageAsync(
        chatId: message.Chat.Id,
        text: weatherData,
        cancellationToken: cancellationToken
    );
}

async Task<string> GetWeatherForecast(double lat, double lon)
{
    string apiKey = "92935eec08b5c63bb765efa3cd1ffaa1";
    string url = $"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&appid={apiKey}&lang=uk&units=metric";

    using HttpClient client = new();
    HttpResponseMessage responseMessage = await client.GetAsync(url);

    if (!responseMessage.IsSuccessStatusCode)
        return "Не вдалося отримати прогноз погоди. Спробуйте пізніше.";

    string body = await responseMessage.Content.ReadAsStringAsync();

    try
    {
        var weather = JsonConvert.DeserializeObject<WeatherDetails>(body);

        if (weather is null)
            throw new Exception("Відповідь сервера порожня.");

        return $"Поточна погода:\n" +
               $"Температура: {weather.Main.Temp} °C\n" +
               $"Вологість: {weather.Main.Humidity}%\n" +
               $"Опис: {weather.Weather.FirstOrDefault()?.Description}";
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"Помилка десеріалізації JSON: {ex.Message}");
        return "Сталася помилка при обробці відповіді сервера.";
    }
}

async Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
{
    Console.WriteLine($"Помилка: {exception.Message}");
    Console.WriteLine($"StackTrace: {exception.StackTrace}");
}



