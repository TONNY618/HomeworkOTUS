namespace HomeworkOTUS.TelegramBot.Scenarios;

public interface IScenarioContextRepository {
	Task<ScenarioContext?> GetContextAsync(long userId, CancellationToken ct);
	Task SetContextAsync(long userId, ScenarioContext context, CancellationToken ct);
	Task ResetContextAsync(long userId, CancellationToken ct);
}
