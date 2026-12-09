using System;
using System.Windows;
using System.Windows.Input;
using todo.Models;

namespace todo
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            TryLogin();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                TryLogin();
            }
        }

        private void TryLogin()
        {
            ErrorText.Text = string.Empty;
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (login.Length == 0 || password.Length == 0)
            {
                ErrorText.Text = "Введите логин и пароль.";
                return;
            }

            UserAccount account;
            try
            {
                account = new Database().Login(login, password);
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Не удалось подключиться к базе данных. " + RootMessage(ex);
                return;
            }

            if (account == null)
            {
                ErrorText.Text = "Неверный логин или пароль.";
                return;
            }

            Session.Current = account;
            var home = new HomeWindow();
            home.Show();
            Close();
        }

        private static string RootMessage(Exception ex)
        {
            while (ex.InnerException != null)
            {
                ex = ex.InnerException;
            }

            return ex.Message;
        }
    }
}
