using System.Collections.Concurrent;

namespace HomeworkOTUS.TelegramBot.Scenarios;

public class InMemoryScenarioContextRepository : IScenarioContextRepository {
	private readonly ConcurrentDictionary<long, ScenarioContext> _contexts = [];

	public Task<ScenarioContext?> GetContextAsync(long userId, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		return Task.FromResult(_contexts.GetValueOrDefault(userId));
	}

	public Task SetContextAsync(long userId, ScenarioContext context, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		context.UserId = userId;
		_contexts[userId] = context;

		return Task.CompletedTask;
	}

	public Task ResetContextAsync(long userId, CancellationToken ct) {
		ct.ThrowIfCancellationRequested();

		_contexts.TryRemove(userId, out _);

		return Task.CompletedTask;
	}
}
