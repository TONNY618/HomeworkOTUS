using System.Text.Json.Serialization;

namespace HomeworkOTUS.Core.Entities;

public class ToDoList {
	public Guid Id {get; init;}
	public ToDoUser User {get; init;}
	public string Name {get; init;}
	public DateTime CreatedAt {get; init;}

	public ToDoList(ToDoUser user, string name) {
		Id = Guid.NewGuid();
		User = user;
		Name = name;
		CreatedAt = DateTime.UtcNow;
	}

	[JsonConstructor]
	private ToDoList(Guid id, ToDoUser user, string name, DateTime createdAt) {
		Id = id;
		User = user;
		Name = name;
		CreatedAt = createdAt;
	}
}
