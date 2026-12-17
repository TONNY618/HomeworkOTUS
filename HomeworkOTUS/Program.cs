using HomeworkOTUS.Core.Services;
using HomeworkOTUS.Infrastructure.DataAccess;
using HomeworkOTUS.TelegramBot;
using HomeworkOTUS.TelegramBot.Scenarios;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace HomeworkOTUS;

internal static class Program {
	private static async Task Main() {
		var token = Environment.GetEnvironmentVariable("OTUS_HOMEWORK_TONNY_TOKEN");
		if (token is null) {
			Console.WriteLine("Токен бота не найден.");
			return;
		}

		using var cts = new CancellationTokenSource();

		ConsoleCancelEventHandler cancelHandler = (_, e) => {
			e.Cancel = true;
			// ReSharper disable once AccessToDisposedClosure
			cts.Cancel();
		};

		Console.CancelKeyPress += cancelHandler;

		try {
			var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
			var userRepository = new FileUserRepository(Path.Combine(dataDir, "users"));
			var toDoRepository = new FileToDoRepository(Path.Combine(dataDir, "todos"));
			var contextRepository = new InMemoryScenarioContextRepository();

			var userService = new UserService(userRepository);
			var toDoService = new ToDoService(toDoRepository);
			var reportService = new ToDoReportService(toDoRepository);
			var toDoListRepository = new FileToDoListRepository(Path.Combine(dataDir, "lists"));
			var toDoListService = new ToDoListService(toDoListRepository);

			IScenario[] scenarios = [
				new AddTaskScenario(userService, toDoService, toDoListService),
				new AddListScenario(userService, toDoListService),
				new DeleteListScenario(userService, toDoListService, toDoService),
			];

			var updateHandler = new UpdateHandler(userService, toDoService, toDoListService, reportService, scenarios, contextRepository);
			var botClient = new TelegramBotClient(token);

			BotCommand[] commands = [
				new() {Command = "cancel", Description = "Отмена команды"},
				new() {Command = "start", Description = "Регистрация"},
				new() {Command = "help", Description = "Справка по командам"},
				new() {Command = "info", Description = "Информация о боте"},
				new() {Command = "addtask", Description = "Создать задачу"},
				new() {Command = "show", Description = "Показать задачи по спискам"},
				new() {Command = "completetask", Description = "Выполнить задачу по Id"},
				new() {Command = "removetask", Description = "Удалить задачу по Id"},
				new() {Command = "report", Description = "Статистика по задачам"},
				new() {Command = "find", Description = "Найти задачи с префиксом"},
			];
			await botClient.SetMyCommands(commands, cancellationToken: cts.Token);

			var receiver = new ReceiverOptions {
				AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery],
				DropPendingUpdates = true,
			};

			botClient.StartReceiving(updateHandler, receiver, cts.Token);

			var me = await botClient.GetMe(cts.Token);
			Console.WriteLine($"{me.FirstName} запущен!");

			while (!cts.IsCancellationRequested) {
				Console.WriteLine("Нажмите клавишу A для выхода");
				var key = Console.ReadKey(intercept: true);

				if (key.Key == ConsoleKey.A) {
					await cts.CancelAsync();
					break;
				}

				me = await botClient.GetMe(cts.Token);
				Console.WriteLine($"Бот: Id = {me.Id}, Имя = {me.FirstName}, Username = @{me.Username}");
			}
		} catch (Exception e) {
			Console.WriteLine($"Ошибка: {e.Message}");
		} finally {
			Console.CancelKeyPress -= cancelHandler;
		}
	}
}
