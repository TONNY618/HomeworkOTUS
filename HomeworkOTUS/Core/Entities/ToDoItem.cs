using System.Text.Json.Serialization;

namespace HomeworkOTUS.Core.Entities;

public class ToDoItem {
	public Guid Id {get; init;}
	public ToDoUser User {get; init;}
	public string Name {get; init;}
	public DateTime CreatedAt {get; init;}
	public DateTime Deadline {get; init;}
	public ToDoItemState State {get; private set;}
	public DateTime? StateChangedAt {get; private set;}
	public ToDoList? List {get; private set;}

	public ToDoItem(ToDoUser user, string name, DateTime deadline, ToDoList? list = null) {
		Id = Guid.NewGuid();
		User = user;
		Name = name;
		CreatedAt = DateTime.UtcNow;
		Deadline = deadline;
		State = ToDoItemState.Active;
		StateChangedAt = null;
		List = list;
	}

	[JsonConstructor]
	private ToDoItem(Guid id, ToDoUser user, string name, DateTime createdAt, DateTime deadline, ToDoItemState state, DateTime? stateChangedAt, ToDoList? list) {
		Id = id;
		User = user;
		Name = name;
		CreatedAt = createdAt;
		Deadline = deadline;
		State = state;
		StateChangedAt = stateChangedAt;
		List = list;
	}

	public void Complete() {
		State = ToDoItemState.Completed;
		StateChangedAt = DateTime.UtcNow;
	}
}
