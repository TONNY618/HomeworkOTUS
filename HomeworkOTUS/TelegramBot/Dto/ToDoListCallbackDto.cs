namespace HomeworkOTUS.TelegramBot.Dto;

public class ToDoListCallbackDto : CallbackDto {
	public Guid? ListId {get; set;}

	public ToDoListCallbackDto(string action, Guid? listId) : base(action) {ListId = listId;}

	public new static ToDoListCallbackDto FromString(string input) {
		var parts = input.Split('|');
		var action = parts[0];
		Guid? listId = parts.Length > 1 && Guid.TryParse(parts[1], out var parsed)
			? parsed
			: null;

		return new ToDoListCallbackDto(action, listId);
	}

	public override string ToString() => $"{base.ToString()}|{ListId}";
}
