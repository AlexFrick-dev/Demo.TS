namespace Ts.Bus;

/// <summary>
/// Топология шины модулей ATISSA в RabbitMQ — как её объявляет интеграция Promatis (<c>Promatis.Integration.RabbitMQ</c>).
/// </summary>
/// <remarks>
/// Очередь событий модуля объявляется с теми же аргументами: RabbitMQ отказывает в объявлении существующей очереди с другими.
/// Exchange событий — <c>direct</c>, ключ маршрутизации буквально <c>Event.*</c>: все модули привязаны одним ключом,
/// каждое событие получают все.
/// </remarks>
public static class BusTopology
{
    public const string EventExchange = "Promatis.Event.Exchange";

    public const string EventRoutingKey = "Event.*";

    public const string DeadEventExchange = "Promatis.DeadEvents.Exchange";

    public const string DeadEventQueue = "Promatis.DeadEvents";

    /// <summary>
    /// Предел очереди событий модуля — умолчание интеграции Promatis.
    /// </summary>
    public const int EventsQueueMaxCount = 50000;

    /// <summary>
    /// Предел очереди мёртвых событий — умолчание интеграции Promatis.
    /// </summary>
    public const int DeadEventsQueueMaxCount = 100000;

    /// <summary>
    /// Очередь событий модуля.
    /// </summary>
    public static string EventQueue(string moduleName) => "Promatis.Events." + moduleName;
}

/// <summary>
/// Конверт сообщения шины: тело — JSON сообщения строкой.
/// </summary>
public class BusMessage
{
    public Guid Id { get; set; }

    /// <summary>
    /// Имя события, например <c>TS_Measurement</c>.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// JSON сообщения события.
    /// </summary>
    public string? Body { get; set; }

    public string? Error { get; set; }

    /// <summary>
    /// Модуль-отправитель: свои события модуль пропускает.
    /// </summary>
    public string? SenderName { get; set; }
}

/// <summary>
/// Вид изменения в событии шины — числа как в <c>Promatis.Core.ChangeType</c>.
/// </summary>
public enum ChangeType
{
    None = 0,
    Create = 1,
    Update = 2,
    Delete = 3,
}
