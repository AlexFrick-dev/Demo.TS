using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ts.Api.Infrastructure;
using Ts.Data;

namespace Ts.Api.Controllers;

/// <summary>
/// CRUD справочника: список, сохранение (пустой <c>UId</c> — новая запись), удаление.
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
public abstract class ReferenceController<TEntity, TDto>(TsDbContext db) : ControllerBase
    where TEntity : class
    where TDto : class
{
    protected TsDbContext Db { get; } = db;

    protected DbSet<TEntity> Set => Db.Set<TEntity>();

    [HttpGet]
    public async Task<List<TDto>> GetList(CancellationToken cancellationToken)
        => await Project(Set.AsNoTracking()).ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<SavingResult> Save(TDto dto, CancellationToken cancellationToken)
    {
        SavingResult result = await ValidateAsync(dto, cancellationToken);
        if (!result.IsSuccess)
            return result;

        Guid uid = UIdOf(dto);
        TEntity? entity;
        if (uid == Guid.Empty)
        {
            entity = await CreateAsync(dto, cancellationToken);
            Set.Add(entity);
        }
        else
        {
            entity = await Set.FindAsync([uid], cancellationToken);
            if (entity == null)
                return SavingResult.Fail("Запись не найдена — её могли удалить");
            await UpdateAsync(entity, dto, cancellationToken);
        }

        await BeforeSaveAsync(entity, cancellationToken);
        await Db.SaveChangesAsync(cancellationToken);
        return SavingResult.Saved(IdOf(entity));
    }

    [HttpGet]
    public async Task<OperationResult> Remove(Guid uid, CancellationToken cancellationToken)
    {
        TEntity? entity = await Set.FindAsync([uid], cancellationToken);
        if (entity != null)
        {
            Set.Remove(entity);
            await Db.SaveChangesAsync(cancellationToken);
        }

        return OperationResult.Success();
    }

    protected abstract IQueryable<TDto> Project(IQueryable<TEntity> query);

    protected abstract Guid UIdOf(TDto dto);

    protected abstract Guid IdOf(TEntity entity);

    protected abstract Task<SavingResult> ValidateAsync(TDto dto, CancellationToken cancellationToken);

    protected abstract Task<TEntity> CreateAsync(TDto dto, CancellationToken cancellationToken);

    protected abstract Task UpdateAsync(TEntity entity, TDto dto, CancellationToken cancellationToken);

    /// <summary>
    /// Перед записью в базу — например, достроить связанные записи.
    /// </summary>
    protected virtual Task BeforeSaveAsync(TEntity entity, CancellationToken cancellationToken) => Task.CompletedTask;
}
