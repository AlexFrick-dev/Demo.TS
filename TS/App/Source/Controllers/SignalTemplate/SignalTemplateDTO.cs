using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Объект передачи данных шаблона сигналов
    /// </summary>
    /// <remarks>Пустой <see cref="UId"/> — новый шаблон</remarks>
    [DataContract]
    public class SignalTemplateDTO
    {
        /// <summary>
        /// Идентификатор
        /// </summary>
        [DataMember]
        public Guid UId { get; set; }

        /// <summary>
        /// Название
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Уровни BrowseName от Objects через <c>/</c>
        /// </summary>
        [DataMember]
        public string Path { get; set; }

        /// <summary>
        /// Маска мнемокода; пусто — путь узла через точку
        /// </summary>
        [DataMember]
        public string MnemoMask { get; set; }

        /// <summary>
        /// Маска описания; пусто — мнемокод
        /// </summary>
        [DataMember]
        public string NameMask { get; set; }

        /// <summary>
        /// Типы значений через запятую; пусто — любой
        /// </summary>
        [DataMember]
        public string DataTypes { get; set; }

        /// <summary>
        /// Исключаемые маски BrowseName переменной через <c>;</c>
        /// </summary>
        [DataMember]
        public string Exclude { get; set; }

        /// <summary>
        /// Период сэмплирования, мс; при <see cref="PeriodFromNode"/> — запасной
        /// </summary>
        [DataMember]
        public int Period { get; set; }

        /// <summary>
        /// Период из <c>MinimumSamplingInterval</c> узла
        /// </summary>
        [DataMember]
        public bool PeriodFromNode { get; set; }

        /// <summary>
        /// Серверы, к которым применён шаблон
        /// </summary>
        [DataMember]
        public List<Guid> ServerUIds { get; set; } = new List<Guid>();

        /// <summary>
        /// Сигналов, заведённых шаблоном; с клиента не принимается
        /// </summary>
        [DataMember]
        public int SignalCount { get; set; }
    }

    /// <summary>
    /// Превью шаблона на сервере: шаблон из формы, ещё не сохранённый
    /// </summary>
    [DataContract]
    public class SignalTemplatePreviewDTO
    {
        /// <summary>
        /// Шаблон из формы
        /// </summary>
        [DataMember]
        public SignalTemplateDTO Template { get; set; }

        /// <summary>
        /// Сервер
        /// </summary>
        [DataMember]
        public Guid ServerUId { get; set; }
    }

    /// <summary>
    /// Порядок шаблонов сервера
    /// </summary>
    [DataContract]
    public class SignalTemplateOrderDTO
    {
        /// <summary>
        /// Сервер
        /// </summary>
        [DataMember]
        public Guid ServerUId { get; set; }

        /// <summary>
        /// Шаблоны сервера по приоритету: первый — главный
        /// </summary>
        [DataMember]
        public List<Guid> TemplateUIds { get; set; } = new List<Guid>();
    }

    /// <summary>
    /// Привязка ручных сигналов к шаблону
    /// </summary>
    [DataContract]
    public class SignalTemplateAdoptDTO
    {
        /// <summary>
        /// Шаблон
        /// </summary>
        [DataMember]
        public Guid TemplateUId { get; set; }

        /// <summary>
        /// Сигналы, заведённые вручную
        /// </summary>
        [DataMember]
        public List<Guid> SignalUIds { get; set; } = new List<Guid>();
    }

    /// <summary>
    /// Что обход шаблонов сделал или сделает с узлом
    /// </summary>
    public enum TemplateScanStatus
    {
        /// <summary>Новый узел — сигнал будет заведён</summary>
        Create = 0,

        /// <summary>Сигнал шаблона — мнемокод, описание или настройки изменятся</summary>
        Update = 1,

        /// <summary>Сигнал шаблона — без изменений</summary>
        Same = 2,

        /// <summary>На узел уже заведён ручной сигнал — не трогается</summary>
        Manual = 3,

        /// <summary>Узел — сигнал другого шаблона</summary>
        OtherTemplate = 4,

        /// <summary>Новый узел забрал шаблон выше по приоритету</summary>
        Claimed = 5,

        /// <summary>Мнемокод занят другим сигналом или не годится — узел пропущен</summary>
        Conflict = 6,

        /// <summary>Сигнал шаблона больше не подходит — отвязывается и становится ручным</summary>
        Unbind = 7,
    }

    /// <summary>
    /// Итог обхода шаблонов сервера
    /// </summary>
    [DataContract]
    public class TemplateScanDTO
    {
        /// <summary>
        /// Сервер прочитан, шаблоны разобраны
        /// </summary>
        [DataMember]
        public bool IsSuccess { get; set; }

        /// <summary>
        /// Текст ошибки; при успехе пусто
        /// </summary>
        [DataMember]
        public string Message { get; set; }

        /// <summary>
        /// Изменения записаны в справочник; превью — <c>false</c>
        /// </summary>
        [DataMember]
        public bool Applied { get; set; }

        /// <summary>
        /// Сервер
        /// </summary>
        [DataMember]
        public string ServerName { get; set; }

        /// <summary>
        /// Узлы и сигналы по шаблонам
        /// </summary>
        [DataMember]
        public List<TemplateScanRowDTO> Rows { get; set; } = new List<TemplateScanRowDTO>();

        /// <summary>
        /// Уровни мнемокода, которые получат описание из шаблона: новые и неправленые (описание — сегмент)
        /// </summary>
        [DataMember]
        public List<TemplateLevelDTO> Levels { get; set; } = new List<TemplateLevelDTO>();

        /// <summary>
        /// Длительность обхода, мс
        /// </summary>
        [DataMember]
        public long ElapsedMs { get; set; }
    }

    /// <summary>
    /// Уровень мнемокода с описанием из шаблона
    /// </summary>
    [DataContract]
    public class TemplateLevelDTO
    {
        /// <summary>
        /// Путь уровня: <c>FURNACE.LINE1</c>
        /// </summary>
        [DataMember]
        public string MnemoCode { get; set; }

        /// <summary>
        /// Описание из шаблона
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Текущее описание; уровня ещё нет — пусто
        /// </summary>
        [DataMember]
        public string OldName { get; set; }
    }

    /// <summary>
    /// Узел или сигнал в итоге обхода
    /// </summary>
    [DataContract]
    public class TemplateScanRowDTO
    {
        /// <summary>
        /// Что будет с узлом
        /// </summary>
        [DataMember]
        public TemplateScanStatus Status { get; set; }

        /// <summary>
        /// Шаблон, поймавший узел
        /// </summary>
        [DataMember]
        public Guid TemplateUId { get; set; }

        /// <summary>
        /// Название шаблона
        /// </summary>
        [DataMember]
        public string TemplateName { get; set; }

        /// <summary>
        /// Путь BrowseName через <c>/</c>; у отвязываемого сигнала — пусто
        /// </summary>
        [DataMember]
        public string Path { get; set; }

        /// <summary>
        /// NodeId узла
        /// </summary>
        [DataMember]
        public string Address { get; set; }

        /// <summary>
        /// Мнемокод по шаблону; у отвязываемого — текущий
        /// </summary>
        [DataMember]
        public string MnemoCode { get; set; }

        /// <summary>
        /// Описание по шаблону
        /// </summary>
        [DataMember]
        public string Name { get; set; }

        /// <summary>
        /// Период по шаблону, мс
        /// </summary>
        [DataMember]
        public int Period { get; set; }

        /// <summary>
        /// Сигнал на узле; новый узел — пусто
        /// </summary>
        [DataMember]
        public Guid? SignalUId { get; set; }

        /// <summary>
        /// Пояснение: что изменится, чей сигнал, с кем конфликт
        /// </summary>
        [DataMember]
        public string Note { get; set; }

        /// <summary>
        /// Описания уровней мнемокода по шаблону: путь → описание
        /// </summary>
        [IgnoreDataMember]
        public Dictionary<string, string> LevelNames { get; set; } = new Dictionary<string, string>();
    }
}
