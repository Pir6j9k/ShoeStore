using System.Windows;
using ShoeStore.Pages;

namespace ShoeStore.Windows
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            LoginFrame.Navigate(new LoginPage());
        }
    }
}
