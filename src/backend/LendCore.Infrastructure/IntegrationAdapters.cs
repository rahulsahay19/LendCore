namespace LendCore.Infrastructure;

public interface IIntegrationAdapter
{
    string Route { get; }
    Task PublishAsync(string payload, CancellationToken cancellationToken);
}

public sealed class SimulatedKafkaAdapter : IIntegrationAdapter
{
    public string Route => "Kafka (simulated)";
    public Task PublishAsync(string payload, CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class SimulatedIbmMqAdapter : IIntegrationAdapter
{
    public string Route => "IBM MQ (simulated)";
    public Task PublishAsync(string payload, CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class SimulatedFileDropAdapter : IIntegrationAdapter
{
    public string Route => "File drop (simulated)";
    public Task PublishAsync(string payload, CancellationToken cancellationToken) => Task.CompletedTask;
}

