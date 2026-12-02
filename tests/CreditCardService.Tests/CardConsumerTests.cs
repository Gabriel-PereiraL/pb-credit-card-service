using System.Reflection;
using System.Text.Json;
using CreditCardService;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace CreditCardService.Tests;

public sealed class CardConsumerTests
{
    [Fact]
    [Trait("Category", "Unit")]
    public async Task Falha_de_ack_sinaliza_recuperacao_sem_repetir_confirmacao()
    {
        await using var provider = new ServiceCollection().AddLogging()
            .AddDbContext<CardDb>(options => options.UseSqlite("Data Source=:memory:"))
            .AddScoped<IssueCards>().BuildServiceProvider();
        var consumer = new CardConsumer(new RabbitMq(new ConfigurationBuilder().Build()),
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<CardConsumer>.Instance);
        var channel = DispatchProxy.Create<IChannel, FailingAcknowledgement>();
        var failed = (FailingAcknowledgement)(object)channel;
        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var message = new PropostaGerada(Guid.NewGuid(), 1, Guid.NewGuid(), Guid.NewGuid(), 0, "Negado", DateTimeOffset.UtcNow);
        var delivery = new BasicDeliverEventArgs("test", 1, false, RabbitMq.Exchange, "PropostaGerada",
            new BasicProperties { MessageId = message.EventId.ToString() }, JsonSerializer.SerializeToUtf8Bytes(message, RabbitMq.Json));

        await consumer.HandleDeliveryAsync(channel, disconnected, delivery, CancellationToken.None);

        Assert.True(disconnected.Task.IsCompletedSuccessfully);
        Assert.Equal(1, failed.AckCalls);
        Assert.Equal(0, failed.NackCalls);
    }

    [Fact]
    [Trait("Category", "Unit")]
    public async Task Falha_de_nack_sinaliza_recuperacao_sem_ack_ou_retry()
    {
        await using var provider = new ServiceCollection().BuildServiceProvider();
        var consumer = new CardConsumer(new RabbitMq(new ConfigurationBuilder().Build()),
            provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<CardConsumer>.Instance);
        var channel = DispatchProxy.Create<IChannel, FailingAcknowledgement>();
        var failed = (FailingAcknowledgement)(object)channel;
        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var delivery = new BasicDeliverEventArgs("test", 1, false, RabbitMq.Exchange, "invalid",
            new BasicProperties { MessageId = "invalid" }, "{"u8.ToArray());

        await consumer.HandleDeliveryAsync(channel, disconnected, delivery, CancellationToken.None);

        Assert.True(disconnected.Task.IsCompletedSuccessfully);
        Assert.Equal(0, failed.AckCalls);
        Assert.Equal(1, failed.NackCalls);
    }

}
