using System.Windows;
using FatSecretmvp.Data.Repositories;
namespace FatSecretmvp;
public partial class App : Application
{
    public DatabaseService Database { get; private set; } = null!;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            Database = new DatabaseService();

            await Database.InitializeAsync();

            MainWindow window = new MainWindow(Database);
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message, "Ошибка запуска приложения", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }
}