using HomeworkOTUS.Core.Entities;
using HomeworkOTUS.Core.Helpers;
using HomeworkOTUS.Core.Services;
using HomeworkOTUS.TelegramBot.Scenarios;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace HomeworkOTUS.TelegramBot;

public class UpdateHandler : IUpdateHandler {
	private readonly IUserService _userService;
	private readonly IToDoService _toDoService;
	private readonly IToDoReportService _toDoReportService;
	private readonly IEnumerable<IScenario> _scenarios;
	private readonly IScenarioContextRepository _contextRepository;

	public UpdateHandler(IUserService userService, IToDoService toDoService, IToDoReportService toDoReportService, IEnumerable<IScenario> scenarios, IScenarioContextRepository contextRepository) {
		_userService = userService;
		_toDoService = toDoService;
		_toDoReportService = toDoReportService;
		_scenarios = scenarios;
		_contextRepository = contextRepository;
	}

	public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken ct) {
		if (update.Message is not {Text: {} raw, From: {} from} msg) return;

		var chat = msg.Chat;
		raw = raw.Trim();

		var userId = from.Id;
		var username = from.Username ?? from.FirstName;
		var user = await _userService.GetUserAsync(userId, ct);

		var parts = raw.Split(' ', 2);
		var command = parts[0].TrimStart('/').ToLower();
		var argument = parts.Length > 1 ? parts[1] : "";

		string[] noRegCommands = ["start", "help", "info", "cancel"];

		try {
			var context = await _contextRepository.GetContextAsync(userId, ct);

			if (raw.Equals("/cancel", StringComparison.OrdinalIgnoreCase)) {
				if (context is null) {
					await SendMsgAsync("Нет активного сценария.");
					return;
				}

				await _contextRepository.ResetContextAsync(userId, ct);
				await SendMsgAsync("Сценарий сброшен. Введите команду:");
				return;
			}

			if (context is not null) {
				await ProcessScenarioAsync(botClient, context, update, ct);
				return;
			}

			if (user is null && !noRegCommands.Contains(command)) {
				await SendMsgAsync($"Без регистрации вам доступны только команды {string.Join(", ", noRegCommands)}");
				return;
			}

			switch (command) {
				case "start":
					if (user is null) {
						user = await _userService.RegisterUserAsync(userId, username, ct);
						await SendMsgAsync($"Здравствуйте, {user.TelegramUserName}. Теперь вам доступно создание задач.");
					} else
						await SendMsgAsync($"Вы уже зарегистрированы: {user.TelegramUserName}");
					break;
				case "help":
					await SendMsgAsync("""
					                   Список всех команд:
					                   /cancel => отменяет текущую команду.
					                   /start => регистрация.
					                   /help => вызывает эту справку.
					                   /info => пишет версию и дату создания этого бота.
					                   /addtask => создаёт задачу.
					                   /showtasks => показывает список активных задач.
					                   /showalltasks => отображает список абсолютно всех задач.
					                   /completetask <id> => помечает задачу как выполненную по её Id.
					                   /removetask <id> => удаляет задачу по её Id.
					                   /report => выводит статистику по задачам.
					                   /find <prefix> => найти задачи, которые начинаются с указанного текста.
					                   """);
					break;
				case "info":
					await SendMsgAsync("""
					                   Информация о программе:
					                   Версия: 0.6.0
					                   Дата создания: 29.09.2026
					                   Дата обновления: 06.12.2026
					                   """);
					break;
				case "addtask":
					var newContext = new ScenarioContext(ScenarioType.AddTask) {
						UserId = userId,
					};

					await ProcessScenarioAsync(botClient, newContext, update, ct);
					break;
				case "showtasks":
					await RevealTasksAsync(await _toDoService.GetActiveByUserIdAsync(user!.UserId, ct), "активных задач", false);
					break;
				case "showalltasks":
					await RevealTasksAsync(await _toDoService.GetAllByUserIdAsync(user!.UserId, ct), "всех задач", true);
					break;
				case "completetask":
					if (!Guid.TryParse(argument, out var compId)) {
						await SendMsgAsync("Неверный формат Id.");
						return;
					}

					await _toDoService.MarkCompletedAsync(compId, ct);

					await SendMsgAsync($"Задача {compId} выполнена.");
					break;
				case "removetask":
					if (!Guid.TryParse(argument, out var remId)) {
						await SendMsgAsync("Неверный формат Id.");
						return;
					}

					await _toDoService.DeleteAsync(remId, ct);

					await SendMsgAsync($"Задача {remId} удалена.");
					break;
				case "report":
					var (total, completed, active, generatedAt) = await _toDoReportService.GetUserStatsAsync(user!.UserId, ct);
					await SendMsgAsync($"{generatedAt:dd.MM.yyyy HH:mm:ss}. Всего: {total}, завершённые: {completed}, активные: {active}.");
					break;
				case "find":
					if (string.IsNullOrWhiteSpace(argument)) {
						await SendMsgAsync("Префикс не может быть пустым.");
						return;
					}

					var foundTasks = await _toDoService.FindAsync(user!, argument, ct);
					await RevealTasksAsync(foundTasks, $"задач с префиксом {argument}", true);
					break;
				default:
					await SendMsgAsync("Неизвестная команда. Введите /help для получения справки.");
					break;
			}
		} catch (OperationCanceledException) {
			throw;
		} catch (Exception e) {
			await SendMsgAsync($"Ошибка: {e.Message}");
		}
		return;

		Task SendMsgAsync(string text, ParseMode parseMode = ParseMode.None) =>
			botClient.SendMessage(
				chat,
				text,
				parseMode: parseMode,
				replyMarkup: user is null ? BotKeyboards.Start : BotKeyboards.Reg,
				cancellationToken: ct);

		async Task RevealTasksAsync(IReadOnlyList<ToDoItem> tasks, string title, bool state) {
			if (tasks.Count == 0) {
				await SendMsgAsync($"Список {title} пуст.");
				return;
			}

			var lines = tasks.Select((t, i) => {
				var statePart = state ? TextHelpers.ClearMark($"({t.State}) ") : "";
				var namePart = TextHelpers.ClearMark(t.Name);
				var createdPart = TextHelpers.ClearMark($"{t.CreatedAt:dd.MM.yyyy HH:mm:ss}");
				var deadlinePart = TextHelpers.ClearMark($"{t.Deadline:dd.MM.yyyy}");
				return $@"{i + 1}\. {statePart}{namePart} \- {createdPart} \(до {deadlinePart}\) \- `{t.Id}`";
			});

			await SendMsgAsync($"""
			                    Список {TextHelpers.ClearMark(title)}:
			                    {string.Join("\n", lines)}
			                    """, ParseMode.MarkdownV2);
		}
	}

	public Task HandleErrorAsync(ITelegramBotClient botClient, Exception e, HandleErrorSource source, CancellationToken ct) {
		var color = Console.ForegroundColor;
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine($"Ошибка ({source}): {e.GetType().Name} - {e.Message}");
		Console.ForegroundColor = color;
		return Task.CompletedTask;
	}

	private IScenario GetScenario(ScenarioType type) =>
		_scenarios.FirstOrDefault(s => s.CanHandle(type)) ??
		throw new InvalidOperationException($"{type} не найден.");

	private async Task ProcessScenarioAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct) {
		var scenario = GetScenario(context.CurrentScenario);

		try {
			var result = await scenario.HandleMessageAsync(bot, context, update, ct);

			if (result == ScenarioResult.Completed)
				await _contextRepository.ResetContextAsync(context.UserId, ct);
			else
				await _contextRepository.SetContextAsync(context.UserId, context, ct);
		} catch {
			await _contextRepository.ResetContextAsync(context.UserId, ct);
			throw;
		}
	}
}
