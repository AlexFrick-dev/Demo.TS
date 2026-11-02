using System;
using System.Collections.Generic;
using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Domain;
using Promatis.MES.DCA.Domain;
using Promatis.MES.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер справочника подразделений
    /// </summary>
    public class UnitController : StandControllerBase<Unit, UnitDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<Unit, UnitDTO> GetConverter() => new UnitConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(UnitDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных подразделения");

            var result = new SavingResult(true);

            if (string.IsNullOrWhiteSpace(dto.MnemoCode))
                result.AddValidationError("Мнемокод обязателен", nameof(dto.MnemoCode));

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Наименование обязательно", nameof(dto.Name));

            if (dto.UnitTypeUId == null)
                result.AddValidationError("Тип подразделения обязателен", nameof(dto.UnitTypeUId));

            using (UnitOfWork.StartReadOnly())
            {
                if (!string.IsNullOrWhiteSpace(dto.MnemoCode) && Repository.Query.Any(x => x.MnemoCode == dto.MnemoCode && x.UId != dto.UId))
                    result.AddValidationError($"Мнемокод {dto.MnemoCode} уже занят", nameof(dto.MnemoCode));

                if (dto.UnitTypeUId != null && !Resolve<IRepository<UnitType>>().Query.Any(x => x.UId == dto.UnitTypeUId))
                    result.AddValidationError("Тип подразделения не найден", nameof(dto.UnitTypeUId));

                if (dto.ParentUId != null)
                {
                    string parentError = ValidateParent(dto.UId, dto.ParentUId.Value);
                    if (parentError != null)
                        result.AddValidationError(parentError, nameof(dto.ParentUId));
                }
            }

            return result;
        }

        /// <summary>
        /// Родитель существует и не замыкает цикл: им не может быть само подразделение или его потомок
        /// </summary>
        private string ValidateParent(Guid unitUId, Guid parentUId)
        {
            // Цепочка предков родителя: id → parent id. Подразделений на стенде единицы — читаем всё.
            Dictionary<Guid, Guid?> parents = Repository.Query
                .Select(x => new { x.UId, ParentUId = x.Parent != null ? x.Parent.UId : (Guid?)null })
                .ToList()
                .ToDictionary(x => x.UId, x => x.ParentUId);

            if (!parents.ContainsKey(parentUId))
                return "Родитель не найден";

            for (Guid? current = parentUId; current != null; current = parents.TryGetValue(current.Value, out Guid? next) ? next : null)
            {
                if (current == unitUId)
                    return "Родителем не может быть само подразделение или его потомок";
            }

            return null;
        }
    }
}
