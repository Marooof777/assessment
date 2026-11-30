using System.Text.Json;
using Confluent.Kafka;

namespace Claims.Api.Messaging;

/// <summary>Example downstream consumer (would be its own Notification service in production).
/// Shows the async side: claimant notifications don't block the officer's HTTP request.</summary>
public class NotificationConsumer(IConfiguration config, ILogger<NotificationConsumer> log) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken ct)
    {
        if (!config.GetValue<bool>("Kafka:Enabled")) return Task.CompletedTask;
        return Task.Run(() =>
        {
            using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
            {
                BootstrapServers = config["Kafka:BootstrapServers"],
                GroupId = "notifications",
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false,
            }).Build();
            consumer.Subscribe(Topics.ClaimEvents);
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var r = consumer.Consume(ct);
                    var e = JsonSerializer.Deserialize<ClaimEventMessage>(r.Message.Value)!;
                    log.LogInformation("Notify {Claimant}: claim {Ref} is now {Status}", e.ClaimantId, e.Reference, e.Status);
                    consumer.Commit(r);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { log.LogWarning(ex, "Consume failed"); }
            }
            consumer.Close();
        }, ct);
    }
}
