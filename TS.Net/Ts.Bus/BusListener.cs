using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Ts.Bus;

/// <summary>
/// Слушатель событий шины: очередь модуля TS, ручное подтверждение после записи в базу.
/// </summary>
/// <remarks>
/// <para>
/// Конфигурация: <c>RabbitMq:Uri</c> — адрес брокера, пусто — шина выключена; <c>RabbitMq:ModuleName</c> — имя модуля на шине
/// (по нему очередь <c>Promatis.Events.{имя}</c>), по умолчанию <c>TS</c>.
/// </para>
/// <para>
/// Ошибка обработки — отказ без повтора: брокер перекладывает сообщение в <c>Promatis.DeadEvents</c>, как интеграция Promatis.
/// Брокер недоступен при старте — повтор подключения; обрыв после — восстановление соединения и подписки клиентом RabbitMQ.
/// </para>
/// </remarks>
public sealed class BusListener(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<BusListener> logger) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string? uri = configuration["RabbitMq:Uri"];
        if (string.IsNullOrWhiteSpace(uri))
        {
            logger.LogWarning("RabbitMq:Uri не задан — измерения DCA по шине не принимаются");
            return;
        }

        string moduleName = configuration["RabbitMq:ModuleName"] is { Length: > 0 } name ? name : "TS";
        var factory = new ConnectionFactory
        {
            Uri = new Uri(uri),
            ClientProvidedName = moduleName,
            RequestedHeartbeat = TimeSpan.FromSeconds(20),
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StartAsync(factory, moduleName, stoppingToken);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Шина недоступна ({Error}) — повтор через {Delay} с", ex.Message, RetryDelay.TotalSeconds);
                await DisposeConnectionAsync();
                try
                {
                    await Task.Delay(RetryDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await DisposeConnectionAsync();
    }

    private async Task StartAsync(ConnectionFactory factory, string moduleName, CancellationToken cancellationToken)
    {
        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
        string queue = BusTopology.EventQueue(moduleName);

        await _channel.ExchangeDeclareAsync(BusTopology.DeadEventExchange, ExchangeType.Direct, durable: true, autoDelete: false,
            cancellationToken: cancellationToken);
        await _channel.QueueDeclareAsync(BusTopology.DeadEventQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-max-length"] = BusTopology.DeadEventsQueueMaxCount },
            cancellationToken: cancellationToken);
        await _channel.QueueBindAsync(BusTopology.DeadEventQueue, BusTopology.DeadEventExchange, BusTopology.EventRoutingKey,
            cancellationToken: cancellationToken);

        await _channel.ExchangeDeclareAsync(BusTopology.EventExchange, ExchangeType.Direct, durable: true, autoDelete: false,
            cancellationToken: cancellationToken);
        await _channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = BusTopology.DeadEventExchange,
                ["x-max-length"] = BusTopology.EventsQueueMaxCount,
            },
            cancellationToken: cancellationToken);
        await _channel.QueueBindAsync(queue, BusTopology.EventExchange, BusTopology.EventRoutingKey, cancellationToken: cancellationToken);

        // По одному: измерения применяются в порядке отправки
        await _channel.BasicQosAsync(0, 1, false, cancellationToken);
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += (_, args) => OnReceivedAsync(args, moduleName);
        await _channel.BasicConsumeAsync(queue, autoAck: false, consumer, cancellationToken);
        logger.LogInformation("Шина: слушаю очередь {Queue}", queue);
    }

    private async Task OnReceivedAsync(BasicDeliverEventArgs args, string moduleName)
    {
        IChannel channel = _channel!;
        try
        {
            await ProcessAsync(args, moduleName);
            await channel.BasicAckAsync(args.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Событие шины не обработано — уходит в {Queue}", BusTopology.DeadEventQueue);
            await channel.BasicRejectAsync(args.DeliveryTag, false);
        }
    }

    private async Task ProcessAsync(BasicDeliverEventArgs args, string moduleName)
    {
        BusMessage message = JsonSerializer.Deserialize<BusMessage>(Encoding.UTF8.GetString(args.Body.Span), JsonOptions)
            ?? throw new InvalidOperationException("Пустое сообщение шины");
        if (message.SenderName == moduleName)
            return;

        if (message.Name != MeasurementMsg.EventName)
        {
            logger.LogTrace("Событие {Name} от {Sender} модулю не нужно", message.Name, message.SenderName);
            return;
        }

        MeasurementMsg measurement = JsonSerializer.Deserialize<MeasurementMsg>(message.Body ?? "", JsonOptions)
            ?? throw new InvalidOperationException("Пустое тело события " + message.Name);

        using IServiceScope scope = scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<MeasurementEventHandler>().HandleAsync(measurement, CancellationToken.None);
    }

    private async Task DisposeConnectionAsync()
    {
        if (_channel != null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }

        if (_connection != null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }
}
