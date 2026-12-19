using HomeworkOTUS.Core.Entities;
using HomeworkOTUS.Core.Services;
using HomeworkOTUS.TelegramBot.Dto;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace HomeworkOTUS.TelegramBot.Scenarios;

public class DeleteListScenario : IScenario {
	private const string UserKey = "User";
	private const string ListKey = "List";

	private readonly IUserService _userService;
	private readonly IToDoListService _toDoListService;
	private readonly IToDoService _toDoService;

	public DeleteListScenario(IUserService userService, IToDoListService toDoListService, IToDoService toDoService) {
		_userService = userService;
		_toDoListService = toDoListService;
		_toDoService = toDoService;
	}

	public bool CanHandle(ScenarioType scenario) => scenario == ScenarioType.DeleteList;

	public async Task<ScenarioResult> HandleMessageAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct) {
		var chat = update.Message?.Chat ?? update.CallbackQuery?.Message?.Chat;
		if (chat is null) return ScenarioResult.Transition;

		switch (context.CurrentStep) {
			case null: {
				var user = await _userService.GetUserAsync(context.UserId, ct)
				           ?? throw new InvalidOperationException("Пользователь не найден.");

				context.Data[UserKey] = user;
				var lists = await _toDoListService.GetUserListsAsync(user.UserId, ct);

				if (lists.Count == 0) {
					await SendMsgAsync("Нет списков для удаления.", BotKeyboards.Reg);

					return ScenarioResult.Completed;
				}

				var buttons = lists
					.Select(l => new[] {InlineKeyboardButton.WithCallbackData(l.Name, new ToDoListCallbackDto("deletelist", l.Id).ToString())})
					.ToArray();

				await SendMsgAsync("Выберите список для удаления:", new InlineKeyboardMarkup(buttons));

				context.CurrentStep = "Approve";
				return ScenarioResult.Transition;
			}
			case "Approve": {
				if (update.CallbackQuery?.Data is not {} data) {
					await SendMsgAsync("Выберите список выше.", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				var dto = ToDoListCallbackDto.FromString(data);
				if (!dto.Action.Equals("deletelist")) {
					await SendMsgAsync("Выберите список выше.", BotKeyboards.Cancel);

					return ScenarioResult.Transition;
				}

				if (dto.ListId is not {} listId) {
					await SendMsgAsync("Некорректный список.", BotKeyboards.Reg);

					return ScenarioResult.Completed;
				}

				var list = await _toDoListService.GetAsync(listId, ct)
				           ?? throw new InvalidOperationException("Список не найден.");

				context.Data[ListKey] = list;

				var keyboard = new InlineKeyboardMarkup([
					[
						InlineKeyboardButton.WithCallbackData("Да", "yes"),
						InlineKeyboardButton.WithCallbackData("Нет", "no"),
					],
				]);

				await SendMsgAsync($"Подтвердите удаление {list.Name}.", keyboard);

				context.CurrentStep = "Delete";
				return ScenarioResult.Transition;
			}
			case "Delete": {
				if (update.CallbackQuery?.Data is not {} data) {
					await bot.SendMessage(chat, "Подтвердите действие.", cancellationToken: ct);

					return ScenarioResult.Transition;
				}

				switch (data) {
					case "yes": {
						var user = (ToDoUser) context.Data[UserKey];
						var list = (ToDoList) context.Data[ListKey];

						var tasks = await _toDoService.GetByUserIdAndListAsync(user.UserId, list.Id, ct);
						foreach (var task in tasks) await _toDoService.DeleteAsync(task.Id, ct);

						await _toDoListService.DeleteAsync(list.Id, ct);
						await SendMsgAsync($"Список {list.Name} удалён.", BotKeyboards.Reg);

						return ScenarioResult.Completed;
					}
					case "no": {
						await SendMsgAsync("Отмена действия.", BotKeyboards.Reg);

						return ScenarioResult.Completed;
					}
					default:
						await SendMsgAsync("Нажмите \"Да\" или \"Нет\"");
						return ScenarioResult.Transition;
				}
			}
			default:
				throw new InvalidOperationException($"Шаг сценария неизвестен: {context.CurrentStep}.");
		}

		Task SendMsgAsync(string text, ReplyMarkup? replyMarkup = null) => bot.SendMessage(
			chat,
			text,
			replyMarkup: replyMarkup,
			cancellationToken: ct
		);
	}
}
