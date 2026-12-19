using ShoeStore.Helpers;
using ShoeStore.Pages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ShoeStore
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static MainWindow Instance { get; private set; }

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;

            // Подписку делаем ДО первого перехода, иначе шапка не обновится
            MainFrame.Navigated += MainFrame_Navigated;
            MainFrame.Navigate(new ProductsPage());
        }

        // Вызывается после каждого перехода между страницами
        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            if (MainFrame.Content is ProductsPage)
            {
                ClearHistory();
            }

            bool isAuthPage = false;

            BackButton.Visibility = MainFrame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;
            LogoutButton.Visibility = isAuthPage ? Visibility.Collapsed : Visibility.Visible;
            UserNameText.Text = isAuthPage ? string.Empty : CurrentUser.FullName;

            // Title страницы сам в заголовок окна не попадает, копируем вручную
            if (MainFrame.Content is Page page)
            {
                Title = page.Title;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            CurrentUser.Clear();
            var application = Application.Current;
            application.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Close();

            var loginWindow = new ShoeStore.Windows.LoginWindow();
            if (loginWindow.ShowDialog() == true)
            {
                var mainWindow = new MainWindow();
                application.MainWindow = mainWindow;
                application.ShutdownMode = ShutdownMode.OnMainWindowClose;
                mainWindow.Show();
            }
            else
            {
                application.Shutdown();
            }
        }

        // Стираем журнал переходов, чтобы «Назад» не вёл на страницы прошлого пользователя
        public void ClearHistory()
        {
            while (MainFrame.CanGoBack)
            {
                MainFrame.RemoveBackEntry();
            }
        }
    }
}
