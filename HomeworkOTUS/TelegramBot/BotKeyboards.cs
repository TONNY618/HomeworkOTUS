using Telegram.Bot.Types.ReplyMarkups;

namespace HomeworkOTUS.TelegramBot;

public static class BotKeyboards {
	public static readonly ReplyKeyboardMarkup Start = new(
		new KeyboardButton[][] {
			[new KeyboardButton("/start")],
		}) {ResizeKeyboard = true};

	public static readonly ReplyKeyboardMarkup Reg = new(
		new KeyboardButton[][] {
			[new KeyboardButton("/addtask")],
			[new KeyboardButton("/showalltasks"), new KeyboardButton("/showtasks")],
			[new KeyboardButton("/report")],
		}) {ResizeKeyboard = true};

	public static readonly ReplyKeyboardMarkup Cancel = new(
		new KeyboardButton[][] {
			[new KeyboardButton("/cancel")],
		}) {ResizeKeyboard = true};
}
