using Claims.Api.Data;
using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Messaging;

/// <summary>Polls the outbox and publishes to Kafka (at-least-once). If Kafka is disabled,
/// messages are logged and marked published so the API still runs standalone.</summary>
public class OutboxPublisher(IServiceScopeFactory scopes, IConfiguration config, ILogger<OutboxPublisher> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var enabled = config.GetValue<bool>("Kafka:Enabled");
        IProducer<string, string>? producer = null;
        if (enabled)
            producer = new ProducerBuilder<string, string>(new ProducerConfig
            {
                BootstrapServers = config["Kafka:BootstrapServers"],
                EnableIdempotence = true,
                Acks = Acks.All,
            }).Build();

        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ClaimsDb>();
                var batch = await db.Outbox.Where(m => m.PublishedAt == null).OrderBy(m => m.Id).Take(50).ToListAsync(ct);
                foreach (var m in batch)
                {
                    if (producer != null)
                        await producer.ProduceAsync(m.Topic, new Message<string, string> { Key = m.Key, Value = m.Payload }, ct);
                    else
                        log.LogInformation("[outbox:kafka-disabled] {Topic} {Payload}", m.Topic, m.Payload);
                    m.PublishedAt = DateTimeOffset.UtcNow;
                }
                if (batch.Count > 0) await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Outbox publish failed; will retry");
            }
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
        producer?.Dispose();
    }
}
