namespace HomeworkOTUS.TelegramBot.Scenarios;

public class InMemoryScenarioContextRepository : IScenarioContextRepository {
	private readonly Dictionary<long, ScenarioContext> _contexts = [];
	private readonly Lock _lock = new();

	public Task<ScenarioContext?> GetContextAsync(long userId, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		lock (_lock) {
			return Task.FromResult(_contexts.GetValueOrDefault(userId));
		}
	}

	public Task SetContextAsync(long userId, ScenarioContext context, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		lock (_lock) {
			context.UserId = userId;
			_contexts[userId] = context;
		}

		return Task.CompletedTask;
	}

	public Task ResetContextAsync(long userId, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		lock (_lock) {
			_contexts.Remove(userId);
		}

		return Task.CompletedTask;
	}
}
