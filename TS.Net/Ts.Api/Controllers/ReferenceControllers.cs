using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Opc.Ua;
using Ts.Api.Infrastructure;
using Ts.Api.Services;
using Ts.Data;
using Ts.Domain;
using Ts.OpcUa;

namespace Ts.Api.Controllers;

public class OpcServerDto
{
    /// <summary>
    /// Пусто — новый сервер.
    /// </summary>
    public Guid UId { get; set; }

    public string? Name { get; set; }

    /// <summary>
    /// Адрес подключения так, как его видит агент сбора.
    /// </summary>
    public string? Endpoint { get; set; }
}

public class OpcConnectionCheckDto
{
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Текст ошибки; при успехе пусто.
    /// </summary>
    public string? Message { get; set; }

    public string? Product { get; set; }

    public string? State { get; set; }

    public string? Security { get; set; }

    public long ElapsedMs { get; set; }
}

public class OpcBrowseDto
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    public List<OpcNodeDto> Nodes { get; set; } = [];
}

public class OpcNodeDto
{
    /// <summary>
    /// <c>nsu=…;s=…</c> — годится в адрес сигнала.
    /// </summary>
    public string? NodeId { get; set; }

    public string? BrowseName { get; set; }

    public string? DisplayName { get; set; }

    public bool IsVariable { get; set; }

    public bool HasChildren { get; set; }

    public string? DataType { get; set; }
}

/// <summary>
/// Справочник серверов OPC UA.
/// </summary>
/// <remarks>Изменение сервера перезаписывает файл входов Telegraf: endpoint входит в секции подписок.</remarks>
[RefreshStand(StandOutput.TelegrafInputs)]
public class OpcServerController(TsDbContext db, OpcUaClients clients) : ReferenceController<OpcServer, OpcServerDto>(db)
{
    /// <summary>
    /// Проверяет соединение с сервером по адресу из формы — сохранять сервер не нужно.
    /// </summary>
    [HttpPost]
    public async Task<OpcConnectionCheckDto> CheckConnection(OpcServerDto dto, CancellationToken cancellationToken)
    {
        string? endpoint = dto.Endpoint?.Trim();
        if (string.IsNullOrEmpty(endpoint) || !endpoint.StartsWith("opc.tcp://", StringComparison.OrdinalIgnoreCase))
            return new OpcConnectionCheckDto { Message = "Адрес подключения начинается с opc.tcp://" };

        Stopwatch watch = Stopwatch.StartNew();
        try
        {
            OpcUaServerInfo info = await clients.Create().CheckConnectionAsync(endpoint, cancellationToken);
            return new OpcConnectionCheckDto
            {
                IsSuccess = true,
                Product = string.Join(" ", new[] { info.ProductName, info.SoftwareVersion }.Where(x => !string.IsNullOrEmpty(x))),
                State = info.State,
                Security = info.SecurityMode == nameof(MessageSecurityMode.None)
                    ? info.SecurityMode
                    : $"{info.SecurityPolicy} / {info.SecurityMode}",
                ElapsedMs = watch.ElapsedMilliseconds,
            };
        }
        catch (Exception e) when (e is ServiceResultException or TimeoutException)
        {
            return new OpcConnectionCheckDto { Message = e.Message, ElapsedMs = watch.ElapsedMilliseconds };
        }
    }

    /// <summary>
    /// Дети узла адресного пространства сервера — для выбора адреса сигнала.
    /// </summary>
    /// <param name="nodeId">NodeId родителя; пусто — папка Objects</param>
    [HttpGet]
    public async Task<OpcBrowseDto> Browse(Guid serverUId, string? nodeId, CancellationToken cancellationToken)
    {
        string? endpoint = await Set.Where(x => x.Id == serverUId).Select(x => x.Endpoint).FirstOrDefaultAsync(cancellationToken);
        if (endpoint == null)
            return new OpcBrowseDto { Message = "Сервер не найден" };

        try
        {
            IReadOnlyList<OpcUaNode> nodes = await clients.Create().BrowseAsync(endpoint, nodeId, cancellationToken);
            return new OpcBrowseDto
            {
                IsSuccess = true,
                Nodes = nodes.Select(x => new OpcNodeDto
                {
                    NodeId = x.NodeId,
                    BrowseName = x.BrowseName,
                    DisplayName = x.DisplayName,
                    IsVariable = x.IsVariable,
                    HasChildren = x.HasChildren,
                    DataType = x.DataType,
                }).ToList(),
            };
        }
        catch (Exception e) when (e is ServiceResultException or TimeoutException)
        {
            return new OpcBrowseDto { Message = e.Message };
        }
    }

    protected override IQueryable<OpcServerDto> Project(IQueryable<OpcServer> query)
        => query.OrderBy(x => x.Name).Select(x => new OpcServerDto { UId = x.Id, Name = x.Name, Endpoint = x.Endpoint });

    protected override Guid UIdOf(OpcServerDto dto) => dto.UId;

    protected override Guid IdOf(OpcServer entity) => entity.Id;

    protected override async Task<SavingResult> ValidateAsync(OpcServerDto dto, CancellationToken cancellationToken)
    {
        var result = SavingResult.Valid();
        string? name = dto.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            result.AddError(nameof(dto.Name), "Наименование обязательно");

        string? endpoint = dto.Endpoint?.Trim();
        if (string.IsNullOrEmpty(endpoint))
            result.AddError(nameof(dto.Endpoint), "Адрес подключения обязателен");
        else if (!endpoint.StartsWith("opc.tcp://", StringComparison.OrdinalIgnoreCase))
            result.AddError(nameof(dto.Endpoint), "Адрес подключения начинается с opc.tcp://");

        if (!string.IsNullOrEmpty(name) && await Set.AnyAsync(x => x.Name == name && x.Id != dto.UId, cancellationToken))
            result.AddError(nameof(dto.Name), $"Сервер {name} уже есть");

        return result;
    }

    protected override Task<OpcServer> CreateAsync(OpcServerDto dto, CancellationToken cancellationToken)
        => Task.FromResult(new OpcServer { Id = Guid.NewGuid(), Name = dto.Name!.Trim(), Endpoint = dto.Endpoint!.Trim() });

    protected override Task UpdateAsync(OpcServer entity, OpcServerDto dto, CancellationToken cancellationToken)
    {
        entity.Name = dto.Name!.Trim();
        entity.Endpoint = dto.Endpoint!.Trim();
        return Task.CompletedTask;
    }
}

public class MnemoLevelDto
{
    public Guid UId { get; set; }

    /// <summary>
    /// Путь уровня — ключ, после создания не меняется.
    /// </summary>
    public string? MnemoCode { get; set; }

    public string? Name { get; set; }
}

/// <summary>
/// Справочник уровней мнемокода: названия узлов дерева.
/// </summary>
public class MnemoLevelController(TsDbContext db) : ReferenceController<MnemoLevel, MnemoLevelDto>(db)
{
    protected override IQueryable<MnemoLevelDto> Project(IQueryable<MnemoLevel> query)
        => query.OrderBy(x => x.MnemoCode).Select(x => new MnemoLevelDto { UId = x.Id, MnemoCode = x.MnemoCode, Name = x.Name });

    protected override Guid UIdOf(MnemoLevelDto dto) => dto.UId;

    protected override Guid IdOf(MnemoLevel entity) => entity.Id;

    protected override async Task<SavingResult> ValidateAsync(MnemoLevelDto dto, CancellationToken cancellationToken)
    {
        var result = SavingResult.Valid();
        string? path = dto.MnemoCode?.Trim();
        if (string.IsNullOrEmpty(path))
            result.AddError(nameof(dto.MnemoCode), "Путь обязателен");
        else if (!MnemoLevels.IsPath(path))
            result.AddError(nameof(dto.MnemoCode), MnemoLevels.PathHint);

        if (string.IsNullOrWhiteSpace(dto.Name))
            result.AddError(nameof(dto.Name), "Название обязательно");

        if (!string.IsNullOrEmpty(path) && await Set.AnyAsync(x => x.MnemoCode == path && x.Id != dto.UId, cancellationToken))
            result.AddError(nameof(dto.MnemoCode), $"Уровень {path} уже есть");

        return result;
    }

    protected override Task<MnemoLevel> CreateAsync(MnemoLevelDto dto, CancellationToken cancellationToken)
        => Task.FromResult(new MnemoLevel { Id = Guid.NewGuid(), MnemoCode = dto.MnemoCode!.Trim(), Name = dto.Name!.Trim() });

    protected override Task UpdateAsync(MnemoLevel entity, MnemoLevelDto dto, CancellationToken cancellationToken)
    {
        // Путь — ключ уровня: меняется только название
        entity.Name = dto.Name!.Trim();
        return Task.CompletedTask;
    }
}

public sealed record SignalStateMapping(int Code, string Label, string Color)
{
    public static SignalStateMapping[] Read(string? json) => json == null ? [] :
        System.Text.Json.JsonSerializer.Deserialize<SignalStateMapping[]>(json)!;

    public static string? Write(SignalStateMapping[]? mappings) => mappings is { Length: > 0 }
        ? System.Text.Json.JsonSerializer.Serialize(mappings)
        : null;
}

public class SignalDto
{
    public Guid UId { get; set; }

    /// <summary>
    /// Ключ ряда в <c>signalvalue</c>; назначает модуль.
    /// </summary>
    public long? Code { get; set; }

    public string? MnemoCode { get; set; }

    /// <summary>
    /// Описание; пусто — мнемокод.
    /// </summary>
    public string? Name { get; set; }

    public Guid OpcServerUId { get; set; }

    public string? OpcServerName { get; set; }

    public string? Address { get; set; }

    public int Period { get; set; }

    /// <summary>
    /// Шаблон, создавший сигнал; пусто — сигнал ручной.
    /// </summary>
    public Guid? TemplateUId { get; set; }

    public string? TemplateName { get; set; }
    public SignalStateMapping[]? StateMappings { get; set; }
}

public sealed record SaveSignalStatesDto(Guid UId, SignalStateMapping[] StateMappings);

public class OpcTagCheckDto
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    public string? Value { get; set; }

    public string? DataType { get; set; }

    public string? Status { get; set; }

    public DateTime? SourceTimestamp { get; set; }

    public long ElapsedMs { get; set; }
}

public class OpcSamplingIntervalDto
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    public double? MinimumSamplingInterval { get; set; }
}

/// <summary>
/// Справочник сигналов.
/// </summary>
/// <remarks>Изменение сигнала перезаписывает входы Telegraf и дашборды наборов: имена сигналов — в заголовках панелей.</remarks>
[RefreshStand(StandOutput.All)]
public class SignalController(TsDbContext db, OpcUaClients clients, StandOutputs stand) : ReferenceController<Signal, SignalDto>(db)
{
    /// <summary>
    /// Читает MinimumSamplingInterval узла по серверу и адресу из формы сигнала.
    /// </summary>
    [HttpPost]
    public async Task<OpcSamplingIntervalDto> SamplingInterval(SignalDto dto, CancellationToken cancellationToken)
    {
        string? address = dto.Address?.Trim();
        if (!OpcNodeAddress.TryParse(address, out _))
            return new OpcSamplingIntervalDto { Message = $"Адрес не разобран: ожидается {OpcNodeAddress.FormatHint}" };

        string? endpoint = await Db.OpcServers.Where(x => x.Id == dto.OpcServerUId)
            .Select(x => x.Endpoint).FirstOrDefaultAsync(cancellationToken);
        if (endpoint == null)
            return new OpcSamplingIntervalDto { Message = "Сервер не выбран" };

        try
        {
            double? interval = await clients.Create().ReadMinimumSamplingIntervalAsync(endpoint, address!, cancellationToken);
            return new OpcSamplingIntervalDto { IsSuccess = true, MinimumSamplingInterval = interval };
        }
        catch (Exception e) when (e is ServiceResultException or TimeoutException)
        {
            return new OpcSamplingIntervalDto { Message = e.Message };
        }
    }

    [HttpPost]
    public async Task<SavingResult> SaveStates(SaveSignalStatesDto dto, CancellationToken cancellationToken)
    {
        var result = SavingResult.Valid();
        ValidateStateMappings(dto.StateMappings, result);
        if (!result.IsSuccess)
            return result;

        var signal = await Set.FindAsync([dto.UId], cancellationToken);
        if (signal == null)
            return SavingResult.Fail("Сигнал не найден");

        signal.StateMappingsJson = SignalStateMapping.Write(dto.StateMappings);
        await Db.SaveChangesAsync(cancellationToken);
        await stand.RefreshAsync(StandOutput.Dashboards);
        return SavingResult.Saved(signal.Id);
    }

    /// <summary>
    /// Читает значение узла по адресу из формы — сохранять сигнал не нужно.
    /// </summary>
    [HttpPost]
    public async Task<OpcTagCheckDto> CheckTag(SignalDto dto, CancellationToken cancellationToken)
    {
        string? address = dto.Address?.Trim();
        if (!OpcNodeAddress.TryParse(address, out _))
            return new OpcTagCheckDto { Message = $"Адрес не разобран: ожидается {OpcNodeAddress.FormatHint}" };

        string? endpoint = await Db.OpcServers.Where(x => x.Id == dto.OpcServerUId).Select(x => x.Endpoint).FirstOrDefaultAsync(cancellationToken);
        if (endpoint == null)
            return new OpcTagCheckDto { Message = "Сервер не выбран" };

        Stopwatch watch = Stopwatch.StartNew();
        try
        {
            OpcUaTagValue value = await clients.Create().ReadValueAsync(endpoint, address!, cancellationToken);
            return new OpcTagCheckDto
            {
                IsSuccess = value.IsGood,
                Message = value.IsGood ? null : $"Статус {value.Status}",
                Value = value.Value,
                DataType = value.DataType,
                Status = value.Status,
                SourceTimestamp = value.SourceTimestamp,
                ElapsedMs = watch.ElapsedMilliseconds,
            };
        }
        catch (Exception e) when (e is ServiceResultException or TimeoutException)
        {
            return new OpcTagCheckDto { Message = e.Message, ElapsedMs = watch.ElapsedMilliseconds };
        }
    }

    protected override IQueryable<SignalDto> Project(IQueryable<Signal> query)
        => query.OrderBy(x => x.MnemoCode).Select(x => new SignalDto
        {
            UId = x.Id,
            Code = x.Code,
            MnemoCode = x.MnemoCode,
            Name = x.Name,
            OpcServerUId = x.OpcServerId,
            OpcServerName = x.OpcServer.Name,
            Address = x.Address,
            Period = x.Period,
            TemplateUId = x.TemplateId,
            TemplateName = x.Template == null ? null : x.Template.Name,
            StateMappings = SignalStateMapping.Read(x.StateMappingsJson),
        });

    protected override Guid UIdOf(SignalDto dto) => dto.UId;

    protected override Guid IdOf(Signal entity) => entity.Id;

    protected override async Task<SavingResult> ValidateAsync(SignalDto dto, CancellationToken cancellationToken)
    {
        var result = SavingResult.Valid();
        string? mnemoCode = dto.MnemoCode?.Trim();
        if (string.IsNullOrEmpty(mnemoCode))
            result.AddError(nameof(dto.MnemoCode), "Мнемокод обязателен");
        else if (!MnemoLevels.IsPath(mnemoCode))
            result.AddError(nameof(dto.MnemoCode), MnemoLevels.PathHint);

        string? address = dto.Address?.Trim();
        if (string.IsNullOrEmpty(address))
            result.AddError(nameof(dto.Address), "Адрес обязателен");
        else if (!OpcNodeAddress.TryParse(address, out _))
            result.AddError(nameof(dto.Address), $"Адрес не разобран: ожидается {OpcNodeAddress.FormatHint}");

        if (!SignalPeriods.All.Contains(dto.Period))
            result.AddError(nameof(dto.Period), $"Период — одно из значений: {string.Join(", ", SignalPeriods.All)} мс");

        if (dto.StateMappings is { } mappings)
            ValidateStateMappings(mappings, result);

        if (dto.OpcServerUId == Guid.Empty || !await Db.OpcServers.AnyAsync(x => x.Id == dto.OpcServerUId, cancellationToken))
            result.AddError(nameof(dto.OpcServerUId), "Сервер обязателен");

        if (!string.IsNullOrEmpty(mnemoCode) && await Set.AnyAsync(x => x.MnemoCode == mnemoCode && x.Id != dto.UId, cancellationToken))
            result.AddError(nameof(dto.MnemoCode), $"Мнемокод {mnemoCode} уже занят");

        if (!string.IsNullOrEmpty(address)
            && await Set.AnyAsync(x => x.OpcServerId == dto.OpcServerUId && x.Address == address && x.Id != dto.UId, cancellationToken))
            result.AddError(nameof(dto.Address), "Этот узел сервера уже заведён другим сигналом");

        return result;
    }

    protected override async Task<Signal> CreateAsync(SignalDto dto, CancellationToken cancellationToken)
    {
        // Ключ ряда — следующий за максимальным: на стенде сигналы заводят вручную, гонки нет
        long code = (await Set.MaxAsync(x => x.Code, cancellationToken) ?? 0) + 1;
        return new Signal
        {
            Id = Guid.NewGuid(),
            Code = code,
            MnemoCode = dto.MnemoCode!.Trim(),
            Name = NameOf(dto),
            OpcServerId = dto.OpcServerUId,
            Address = dto.Address!.Trim(),
            Period = dto.Period,
            StateMappingsJson = SignalStateMapping.Write(dto.StateMappings),
        };
    }

    protected override Task UpdateAsync(Signal entity, SignalDto dto, CancellationToken cancellationToken)
    {
        string mnemoCode = dto.MnemoCode!.Trim();
        string address = dto.Address!.Trim();
        string name = NameOf(dto);

        // Ручная правка сигнала шаблона отвязывает его: иначе следующий обход вернёт значения шаблона
        if (entity.TemplateId != null && (entity.MnemoCode != mnemoCode || entity.Name != name
            || entity.OpcServerId != dto.OpcServerUId || entity.Address != address || entity.Period != dto.Period))
            entity.TemplateId = null;

        entity.MnemoCode = mnemoCode;
        entity.Name = name;
        entity.OpcServerId = dto.OpcServerUId;
        entity.Address = address;
        entity.Period = dto.Period;
        if (dto.StateMappings != null)
            entity.StateMappingsJson = SignalStateMapping.Write(dto.StateMappings);
        return Task.CompletedTask;
    }

    protected override Task BeforeSaveAsync(Signal entity, CancellationToken cancellationToken)
        => MnemoLevels.EnsureAsync(Db, [entity.MnemoCode!], cancellationToken: cancellationToken);

    private static void ValidateStateMappings(SignalStateMapping[]? mappings, SavingResult result)
    {
        if (mappings == null || mappings.Any(m => m == null || string.IsNullOrWhiteSpace(m.Label) || m.Color == null
            || !System.Text.RegularExpressions.Regex.IsMatch(m.Color, @"\A#[0-9a-fA-F]{6}\z")))
            result.AddError(nameof(SignalDto.StateMappings), "Для каждого состояния укажи подпись и цвет.");
        else if (mappings.DistinctBy(m => m.Code).Count() != mappings.Length)
            result.AddError(nameof(SignalDto.StateMappings), "Коды состояний должны быть уникальными.");
    }

    private static string NameOf(SignalDto dto) => string.IsNullOrWhiteSpace(dto.Name) ? dto.MnemoCode!.Trim() : dto.Name.Trim();
}
