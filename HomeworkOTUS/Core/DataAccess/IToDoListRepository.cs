using HomeworkOTUS.Core.Entities;

namespace HomeworkOTUS.Core.DataAccess;

public interface IToDoListRepository {
	Task<ToDoList?> GetAsync(Guid id, CancellationToken ct);
	Task<IReadOnlyList<ToDoList>> GetByUserIdAsync(Guid id, CancellationToken ct);
	Task AddAsync(ToDoList list, CancellationToken ct);
	Task DeleteAsync(Guid id, CancellationToken ct);
	Task<bool> ExistsByNameAsync(Guid userId, string name, CancellationToken ct);
}
