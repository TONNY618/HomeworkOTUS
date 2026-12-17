using HomeworkOTUS.Core.Entities;

namespace HomeworkOTUS.Core.Services;

public interface IToDoListService {
	Task<ToDoList> AddAsync(ToDoUser user, string name, CancellationToken ct);
	Task<ToDoList?> GetAsync(Guid id, CancellationToken ct);
	Task DeleteAsync(Guid id, CancellationToken ct);
	Task<IReadOnlyList<ToDoList>> GetUserListsAsync(Guid userId, CancellationToken ct);
}
