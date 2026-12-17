using HomeworkOTUS.Core.DataAccess;
using HomeworkOTUS.Core.Entities;

namespace HomeworkOTUS.Core.Services;

public class ToDoListService : IToDoListService {
	private const int MaxLength = 10;
	private readonly IToDoListRepository _repository;

	public ToDoListService(IToDoListRepository repository) {_repository = repository;}

	public async Task<ToDoList> AddAsync(ToDoUser user, string name, CancellationToken ct) {
		if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название списка не может быть пустым.");

		name = name.Trim();

		if (name.Length > MaxLength) throw new ArgumentException($"Название списка не может быть длиннее {MaxLength}.");

		if (await _repository.ExistsByNameAsync(user.UserId, name, ct)) throw new ArgumentException("Список с таким названием уже существует.");

		var list = new ToDoList(user, name);
		await _repository.AddAsync(list, ct);
		return list;
	}

	public Task<ToDoList?> GetAsync(Guid id, CancellationToken ct) => _repository.GetAsync(id, ct);

	public Task DeleteAsync(Guid id, CancellationToken ct) => _repository.DeleteAsync(id, ct);

	public Task<IReadOnlyList<ToDoList>> GetUserListsAsync(Guid userId, CancellationToken ct) => _repository.GetByUserIdAsync(userId, ct);
}
