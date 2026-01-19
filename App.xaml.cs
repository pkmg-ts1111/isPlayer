using System.Configuration;
using System.Data;
using System.Windows;
using isPlayer.ViewModels;
using isPlayer.Views;

namespace isPlayer
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
	// bug issue [1]
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 這種做法基本上是綁死特定 View，簡單但沒擴充性
            var dialogService = new DialogService();
            var vm = new MainViewModel(dialogService);

            var mainWindow = new MainWindow
            {
                DataContext = vm
            };
            // shortcomings [3]
            mainWindow.myOnClosing();
            mainWindow.Show();
        }
    }

}
