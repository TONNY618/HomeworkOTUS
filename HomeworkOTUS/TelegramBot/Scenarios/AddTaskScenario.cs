using System.Globalization;
using HomeworkOTUS.Core.Entities;
using HomeworkOTUS.Core.Helpers;
using HomeworkOTUS.Core.Services;
using HomeworkOTUS.TelegramBot.Dto;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace HomeworkOTUS.TelegramBot.Scenarios;

public class AddTaskScenario : IScenario {
	private const string UserKey = "User";
	private const string NameKey = "Name";
	private const string DeadlineKey = "Deadline";

	private readonly IUserService _userService;
	private readonly IToDoService _toDoService;
	private readonly IToDoListService _toDoListService;

	public AddTaskScenario(IUserService userService, IToDoService toDoService, IToDoListService toDoListService) {
		_userService = userService;
		_toDoService = toDoService;
		_toDoListService = toDoListService;
	}

	public bool CanHandle(ScenarioType scenario) => scenario == ScenarioType.AddTask;

	public async Task<ScenarioResult> HandleMessageAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct) {
		var chat = update.Message?.Chat ?? update.CallbackQuery?.Message?.Chat;
		if (chat is null) return ScenarioResult.Transition;

		switch (context.CurrentStep) {
			case null: {
				var user = await _userService.GetUserAsync(context.UserId, ct)
				           ?? throw new InvalidOperationException("Пользователь не найден.");

				context.Data[UserKey] = user;
				await SendMsgAsync("Введите название задачи:", BotKeyboards.Cancel);

				context.CurrentStep = "Name";
				return ScenarioResult.Transition;
			}
			case "Name": {
				if (update.Message is not {} msg) return ScenarioResult.Transition;

				if (string.IsNullOrWhiteSpace(msg.Text)) {
					await SendMsgAsync("Описание задачи не может быть пустым. Введите название:", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				context.Data[NameKey] = msg.Text.Trim();
				await SendMsgAsync("Введите дедлайн в виде dd.MM.yyyy:", BotKeyboards.Cancel);

				context.CurrentStep = "Deadline";
				return ScenarioResult.Transition;
			}
			case "Deadline": {
				if (update.Message is not {} msg) return ScenarioResult.Transition;

				if (!DateTime.TryParseExact(msg.Text?.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var deadline)) {
					await SendMsgAsync("Неверный формат даты. dd.MM.yyyy:", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				context.Data[DeadlineKey] = deadline;

				var user = (ToDoUser) context.Data[UserKey];
				var lists = await _toDoListService.GetUserListsAsync(user.UserId, ct);

				List<InlineKeyboardButton[]> rows = [
					[InlineKeyboardButton.WithCallbackData("Без списка", new ToDoListCallbackDto("addtask", null).ToString())],
				];

				rows.AddRange(lists.Select(l => new[] {
					InlineKeyboardButton.WithCallbackData(l.Name, new ToDoListCallbackDto("addtask", l.Id).ToString()),
				}));

				await SendMsgAsync("Выберите список:", new InlineKeyboardMarkup(rows));

				context.CurrentStep = "List";
				return ScenarioResult.Transition;
			}
			case "List": {
				if (update.CallbackQuery?.Data is not {} data) {
					await SendMsgAsync("Выберите список выше.", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				var dto = ToDoListCallbackDto.FromString(data);
				if (!dto.Action.Equals("addtask")) {
					await SendMsgAsync("Неверный список.", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				var list = dto.ListId is {} listId
					? await _toDoListService.GetAsync(listId, ct)
					: null;

				var user = (ToDoUser) context.Data[UserKey];
				var name = (string) context.Data[NameKey];
				var deadline = (DateTime) context.Data[DeadlineKey];

				var newItem = await _toDoService.AddAsync(user, name, deadline, list, ct);
				await SendMsgAsync(
					$"""Задача "{TextHelpers.ClearMark(newItem.Name)}" с дедлайном {TextHelpers.ClearMark(newItem.Deadline.ToString("dd.MM.yyyy"))} добавлена в список \(`{TextHelpers.ClearMark(newItem.Id.ToString())}`\)\.""",
					BotKeyboards.Reg,
					ParseMode.MarkdownV2
				);

				return ScenarioResult.Completed;
			}
			default:
				throw new InvalidOperationException($"Шаг сценария неизвестен: {context.CurrentStep}.");
		}

		Task SendMsgAsync(string text, ReplyMarkup? replyMarkup = null, ParseMode parseMode = ParseMode.None) => bot.SendMessage(
			chat,
			text,
			parseMode: parseMode,
			replyMarkup: replyMarkup,
			cancellationToken: ct
		);
	}
}
