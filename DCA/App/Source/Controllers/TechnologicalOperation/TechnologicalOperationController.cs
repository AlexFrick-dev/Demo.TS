using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.MES.DCA.Domain;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Контроллер справочника технологических операций
    /// </summary>
    public class TechnologicalOperationController : StandControllerBase<TechnologicalOperation, TechnologicalOperationDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<TechnologicalOperation, TechnologicalOperationDTO> GetConverter() => new TechnologicalOperationConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(TechnologicalOperationDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных операции");

            var result = new SavingResult(true);

            if (string.IsNullOrWhiteSpace(dto.MnemoCode))
                result.AddValidationError("Мнемокод обязателен", nameof(dto.MnemoCode));

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Наименование обязательно", nameof(dto.Name));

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
