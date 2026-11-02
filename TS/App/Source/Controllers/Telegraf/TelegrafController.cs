using System.Net;
using System.Net.Http;
using System.Text;
using System.Web.Http;
using Promatis.Controllers;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Конфигурация агента временных рядов
    /// </summary>
    [AllowAnonymous]
    public class TelegrafController : ApiControllerBase
    {
        /// <summary>
        /// Тот же текст, что в файле входов, — для диагностики
        /// </summary>
        [HttpGet]
        public HttpResponseMessage GetConfig() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(TelegrafInputs.Build(), Encoding.UTF8, "text/plain"),
        };

        /// <summary>
        /// Перезаписывает файл входов
        /// </summary>
        /// <returns>Путь к файлу; пусто — путь не настроен</returns>
        [HttpPost]
        public string WriteConfig() => TelegrafInputs.Write();
    }
}
