using System;
using System.Windows;
using SmartPurchasingSystem.Database;
using SmartPurchasingSystem.Views; // We'll create our Windows under Views namespace

namespace SmartPurchasingSystem
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 1. Initialize the MySQL Database
            DatabaseHelper.InitializeDatabase();

            // 2. Open Login Window
            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}
