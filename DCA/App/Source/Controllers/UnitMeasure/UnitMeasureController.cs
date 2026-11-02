using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.MES.Domain;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер справочника единиц измерения
    /// </summary>
    public class UnitMeasureController : StandControllerBase<UnitMeasure, UnitMeasureDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<UnitMeasure, UnitMeasureDTO> GetConverter() => new UnitMeasureConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(UnitMeasureDTO dto)
        {
            var result = new SavingResult(true);

            if (dto == null)
                return new SavingResult(false, "Нет данных единицы измерения");

            if (dto.Code == null)
                result.AddValidationError("Код обязателен", nameof(dto.Code));

            if (string.IsNullOrWhiteSpace(dto.MnemoCode))
                result.AddValidationError("Мнемокод обязателен", nameof(dto.MnemoCode));

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Наименование обязательно", nameof(dto.Name));

            if (dto.Precision < 0)
                result.AddValidationError("Точность не может быть отрицательной", nameof(dto.Precision));

            using (UnitOfWork.StartReadOnly())
            {
                if (dto.Code != null && Repository.Query.Any(x => x.Code == dto.Code && x.UId != dto.UId))
                    result.AddValidationError($"Код {dto.Code} уже занят", nameof(dto.Code));

                if (!string.IsNullOrWhiteSpace(dto.MnemoCode) && Repository.Query.Any(x => x.MnemoCode == dto.MnemoCode && x.UId != dto.UId))
                    result.AddValidationError($"Мнемокод {dto.MnemoCode} уже занят", nameof(dto.MnemoCode));
            }

            return result;
        }
    }
}
