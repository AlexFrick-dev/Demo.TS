using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Demo.MES.TS.DCA.Domain;
using Promatis.Domain;
using Promatis.MES.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер справочника технологических параметров
    /// </summary>
    public class TechnologicalParameterController : StandControllerBase<TechnologicalParameter, TechnologicalParameterDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<TechnologicalParameter, TechnologicalParameterDTO> GetConverter() => new TechnologicalParameterConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(TechnologicalParameterDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных параметра");

            var result = new SavingResult(true);

            if (string.IsNullOrWhiteSpace(dto.MnemoCode))
                result.AddValidationError("Мнемокод обязателен", nameof(dto.MnemoCode));

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Наименование обязательно", nameof(dto.Name));

            if (dto.UnitMeasureUId == null)
                result.AddValidationError("Единица измерения обязательна", nameof(dto.UnitMeasureUId));

            using (UnitOfWork.StartReadOnly())
            {
                if (!string.IsNullOrWhiteSpace(dto.MnemoCode) && Repository.Query.Any(x => x.MnemoCode == dto.MnemoCode && x.UId != dto.UId))
                    result.AddValidationError($"Мнемокод {dto.MnemoCode} уже занят", nameof(dto.MnemoCode));

                if (dto.UnitMeasureUId != null && !Resolve<IRepository<UnitMeasure>>().Query.Any(x => x.UId == dto.UnitMeasureUId))
                    result.AddValidationError("Единица измерения не найдена", nameof(dto.UnitMeasureUId));
            }

            return result;
        }
    }
}
