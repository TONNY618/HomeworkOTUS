using HomeworkOTUS.Core.Entities;
using HomeworkOTUS.Core.Services;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace HomeworkOTUS.TelegramBot.Scenarios;

public class AddListScenario : IScenario {
	private const string UserKey = "User";

	private readonly IUserService _userService;
	private readonly IToDoListService _toDoListService;

	public AddListScenario(IUserService userService, IToDoListService toDoListService) {
		_userService = userService;
		_toDoListService = toDoListService;
	}

	public bool CanHandle(ScenarioType scenario) => scenario == ScenarioType.AddList;

	public async Task<ScenarioResult> HandleMessageAsync(ITelegramBotClient bot, ScenarioContext context, Update update, CancellationToken ct) {
		var chat = update.Message?.Chat ?? update.CallbackQuery?.Message?.Chat;
		if (chat is null) return ScenarioResult.Transition;

		switch (context.CurrentStep) {
			case null: {
				var user = await _userService.GetUserAsync(context.UserId, ct)
				           ?? throw new InvalidOperationException("Пользователь не найден.");

				context.Data[UserKey] = user;
				await SendMsgAsync("Введите название списка:", BotKeyboards.Cancel);

				context.CurrentStep = "Name";
				return ScenarioResult.Transition;
			}
			case "Name": {
				if (update.Message?.Text is not {} text || string.IsNullOrWhiteSpace(text)) {
					await SendMsgAsync("Название списка не может быть пустым. Введите название:", BotKeyboards.Cancel);
					return ScenarioResult.Transition;
				}

				var user = (ToDoUser) context.Data[UserKey];
				var list = await _toDoListService.AddAsync(user, text, ct);

				await SendMsgAsync($"Список {list.Name} создан.", BotKeyboards.Reg);
				return ScenarioResult.Completed;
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
