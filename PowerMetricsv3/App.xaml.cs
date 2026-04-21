using System.Windows;
using PowerMetricsv3.Data;

namespace PowerMetricsv3
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Создание БД + таблиц + admin/admin при первом запуске
            Database.Initialize();
        }
    }
}
