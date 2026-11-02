using Promatis.Core;
using Promatis.Domain;
using Promatis.Domain.Interface;
using Promatis.IoC.DryIoc;
using Promatis.Migration.NH;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.DCA.DataInit
{
    /// <summary>
    /// Начальные данные стенда
    /// </summary>
    /// <remarks>Справочники ведутся через API модуля</remarks>
    public class DataSeed : NHDataSeed
    {
        /// <inheritdoc />
        protected override void Configure()
        {
            IocContext.Initialize(new DryIocContainer());
            Register<IReferenceBaseValidator, ReferenceBaseValidator>();
            base.Configure();
        }
    }
}
