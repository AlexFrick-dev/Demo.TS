using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Фабрика уровня мнемокода
    /// </summary>
    public class MnemoLevelFactory : ReferenceFactoryBase<MnemoLevel>
    {
        /// <summary>
        /// Создаёт уровень
        /// </summary>
        /// <param name="path">Путь уровня от корня</param>
        /// <param name="name">Русское название</param>
        public MnemoLevel Create(string path, string name)
        {
            MnemoLevel level = Create(name, (long?)null);
            level.MnemoCode = path;
            return level;
        }
    }
}
