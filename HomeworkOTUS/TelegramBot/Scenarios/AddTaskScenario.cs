using System.Globalization;
using HomeworkOTUS.Core.Entities;
using HomeworkOTUS.Core.Helpers;
using HomeworkOTUS.Core.Services;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace HomeworkOTUS.TelegramBot.Scenarios;

public class AddTaskScenario : IScenario {
	private const string UserKey = "User";
	private const string NameKey = "Name";

	private readonly IUserService _userService;
	private readonly IToDoService _toDoService;

	public AddTaskScenario(IUserService userService, IToDoService toDoService) {
		_userService = userService;
		_toDoService = toDoService;
	}

	public bool CanHandle(ScenarioType scenario) => scenario == ScenarioType.AddTask;

	public async Task<ScenarioResult> HandleMessageAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct) {
		if (update.Message is not {Chat: var chat} msg)
			return ScenarioResult.Transition;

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
				if (!DateTime.TryParseExact(msg.Text?.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var deadline)) {
					await SendMsgAsync("Неверный формат даты. dd.MM.yyyy:", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				var user = (ToDoUser) context.Data[UserKey];
				var name = (string) context.Data[NameKey];

				var newItem = await _toDoService.AddAsync(user, name, deadline, ct);
				await SendMsgAsync(
					$"""Задача "{TextHelpers.ClearMark(newItem.Name)}" с дедлайном {TextHelpers.ClearMark(newItem.Deadline.ToString("dd.MM.yyyy"))} добавлена в список \(`{TextHelpers.ClearMark(newItem.Id.ToString())}`\)\.""",
					BotKeyboards.Reg,
					ParseMode.MarkdownV2);

				return ScenarioResult.Completed;
			}
			default:
				throw new InvalidOperationException($"Шаг сценария неизвестен: {context.CurrentStep}");
		}

		Task SendMsgAsync(string text, ReplyKeyboardMarkup? keyboard = null, ParseMode parseMode = ParseMode.None) =>
			bot.SendMessage(
				chat,
				text,
				parseMode: parseMode,
				replyMarkup: keyboard,
				cancellationToken: ct);
	}
}
