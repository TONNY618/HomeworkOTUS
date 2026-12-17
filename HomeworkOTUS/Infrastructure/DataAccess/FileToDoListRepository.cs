using System.Text.Json;
using HomeworkOTUS.Core.DataAccess;
using HomeworkOTUS.Core.Entities;

namespace HomeworkOTUS.Infrastructure.DataAccess;

public class FileToDoListRepository : IToDoListRepository {
	private static readonly JsonSerializerOptions JsonOptions = new() {WriteIndented = true};
	private readonly string _basePath;

	public FileToDoListRepository(string basePath) {
		ArgumentException.ThrowIfNullOrWhiteSpace(basePath);
		_basePath = basePath;
		Directory.CreateDirectory(_basePath);
	}

	public async Task<ToDoList?> GetAsync(Guid id, CancellationToken ct) {
		var path = GetListPath(id);
		if (!File.Exists(path))
			return null;

		await using var stream = File.OpenRead(path);
		return await JsonSerializer.DeserializeAsync<ToDoList>(stream, JsonOptions, ct);
	}

	public async Task<IReadOnlyList<ToDoList>> GetByUserIdAsync(Guid userId, CancellationToken ct) {
		List<ToDoList> lists = [];

		foreach (var file in Directory.EnumerateFiles(_basePath, "*.json")) {
			ct.ThrowIfCancellationRequested();

			await using var stream = File.OpenRead(file);
			var list = await JsonSerializer.DeserializeAsync<ToDoList>(stream, JsonOptions, ct);

			if (list?.User.UserId == userId)
				lists.Add(list);
		}

		return lists;
	}

	public async Task AddAsync(ToDoList list, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		var path = GetListPath(list.Id);
		await using var stream = File.Create(path);
		await JsonSerializer.SerializeAsync(stream, list, JsonOptions, ct);
	}

	public Task DeleteAsync(Guid id, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		var path = GetListPath(id);
		if (File.Exists(path))
			File.Delete(path);

		return Task.CompletedTask;
	}

	public async Task<bool> ExistsByNameAsync(Guid userId, string name, CancellationToken ct) {
		var lists = await GetByUserIdAsync(userId, ct);
		return lists.Any(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
	}

	private string GetListPath(Guid id) => Path.Combine(_basePath, $"{id}.json");
}
