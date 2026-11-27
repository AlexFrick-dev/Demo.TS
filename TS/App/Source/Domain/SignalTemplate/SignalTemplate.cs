using System;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Шаблон сигналов — правило, по которому модуль сам заводит сигналы из дерева сервера OPC UA
    /// </summary>
    /// <remarks>
    /// <see cref="Path"/> — уровни BrowseName от Objects через <c>/</c>: литерал, маска <c>*</c>, захват <c>{имя}</c>
    /// или <c>{имя:маска|маска}</c>; последний уровень — переменная. Из захватов по <see cref="MnemoMask"/> и <see cref="NameMask"/>
    /// собираются мнемокод и описание. Шаблон применяется к серверам через <see cref="OpcServerTemplate"/>;
    /// сигнал, созданный шаблоном, ссылается на него — <see cref="Signal.Template"/>.
    /// </remarks>
    public class SignalTemplate : DomainObject
    {
        protected SignalTemplate()
        {
        }

        protected internal SignalTemplate(Guid uid) : base(uid)
        {
        }

        /// <summary>
        /// Название
        /// </summary>
        public virtual string Name { get; set; }

        /// <summary>
        /// Уровни пути от Objects через <c>/</c>: <c>Furnaces/WBF_Zone{zone}_Burner{burner}/{sig}</c>
        /// </summary>
        public virtual string Path { get; set; }

        /// <summary>
        /// Маска мнемокода из захватов: <c>WBF.ZONE{zone}.BURNER{burner}.{sig}</c>; пусто — путь узла через точку
        /// </summary>
        public virtual string MnemoMask { get; set; }

        /// <summary>
        /// Маска описания из захватов; пусто — мнемокод
        /// </summary>
        public virtual string NameMask { get; set; }

        /// <summary>
        /// Типы значений переменной через запятую: <c>Double,Int32,Boolean</c>; пусто — любой
        /// </summary>
        public virtual string DataTypes { get; set; }

        /// <summary>
        /// Маски BrowseName переменной через <c>;</c>, которые не берутся: <c>*_Diag;Spare*</c>; пусто — нет исключений
        /// </summary>
        public virtual string Exclude { get; set; }

        /// <summary>
        /// Настройки создаваемых сигналов
        /// </summary>
        public virtual SignalSettings Settings { get; set; } = new SignalSettings();
    }
}
