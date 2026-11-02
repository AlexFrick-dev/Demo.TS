using System;
using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.MES.Domain;
using Promatis.MES.Domain.Interface;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер справочника типов подразделений
    /// </summary>
    public class UnitTypeController : StandControllerBase<UnitType, UnitTypeDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<UnitType, UnitTypeDTO> GetConverter() => new UnitTypeConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(UnitTypeDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных типа подразделения");

            var result = new SavingResult(true);

            if (string.IsNullOrWhiteSpace(dto.MnemoCode))
                result.AddValidationError("Мнемокод обязателен", nameof(dto.MnemoCode));

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Наименование обязательно", nameof(dto.Name));

            if (dto.UnitKind == UnitKind.None || !Enum.IsDefined(typeof(UnitKind), dto.UnitKind))
                result.AddValidationError("Вид подразделения обязателен", nameof(dto.UnitKind));

            if (!string.IsNullOrWhiteSpace(dto.MnemoCode))
            {
                using (UnitOfWork.StartReadOnly())
                {
                    if (Repository.Query.Any(x => x.MnemoCode == dto.MnemoCode && x.UId != dto.UId))
                        result.AddValidationError($"Мнемокод {dto.MnemoCode} уже занят", nameof(dto.MnemoCode));
                }
            }

            return result;
        }
    }
}
