using System.Linq;
using Promatis.Controllers;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Контроллер словаря уровней мнемокода
    /// </summary>
    /// <remarks>Уровни недостающих путей заводит сохранение сигнала (<see cref="MnemoLevels.Ensure"/>); здесь их называют</remarks>
    public class MnemoLevelController : StandControllerBase<MnemoLevel, MnemoLevelDTO>
    {
        /// <inheritdoc />
        protected override ConverterBase<MnemoLevel, MnemoLevelDTO> GetConverter() => new MnemoLevelConverter();

        /// <inheritdoc />
        protected override SavingResult Validate(MnemoLevelDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных уровня");

            var result = new SavingResult(true);

            string path = dto.MnemoCode?.Trim();
            if (string.IsNullOrEmpty(path))
                result.AddValidationError("Путь обязателен", nameof(dto.MnemoCode));
            else if (!MnemoLevels.IsPath(path))
                result.AddValidationError("Уровни через точку: латиница, цифры, подчёркивание", nameof(dto.MnemoCode));

            if (string.IsNullOrWhiteSpace(dto.Name))
                result.AddValidationError("Название обязательно", nameof(dto.Name));

            using (UnitOfWork.StartReadOnly())
            {
                if (!string.IsNullOrEmpty(path) && Repository.Query.Any(x => x.MnemoCode == path && x.UId != dto.UId))
                    result.AddValidationError($"Уровень {path} уже есть", nameof(dto.MnemoCode));
            }

            return result;
        }
    }
}
