namespace HomeworkOTUS.TelegramBot.Dto;

public class CallbackDto {
	public string Action {get; set;}

	public CallbackDto(string action) {Action = action;}

	public static CallbackDto FromString(string input) {
		var parts = input.Split('|');
		return new CallbackDto(parts[0]);
	}

	public override string ToString() => Action;
}
