using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using todo.Models;

namespace todo
{
    public partial class HomeWindow : Window
    {
        private sealed class RoleOption
        {
            public string Code { get; set; }
            public string Title { get; set; }

            public override string ToString()
            {
                return Title;
            }
        }

        private readonly Database db = new Database();

        public HomeWindow()
        {
            InitializeComponent();
            Loaded += HomeWindow_Loaded;
        }

        private void HomeWindow_Loaded(object sender, RoutedEventArgs e)
        {
            UserAccount current = Session.Current;
            if (current == null)
            {
                Close();
                return;
            }

            TitleText.Text = current.Login + " — " + current.RoleTitle;

            if (!current.IsAdmin)
            {
                UserWelcomeText.Visibility = Visibility.Visible;
                UserWelcomeText.Text = "Вы вошли как пользователь.";
                return;
            }

            UsersGrid.Visibility = Visibility.Visible;
            Title = "Пользователи";

            if (current.IsSuperAdmin)
            {
                AssignPanel.Visibility = Visibility.Visible;
                RoleCombo.ItemsSource = new List<RoleOption>
                {
                    new RoleOption { Code = "admin", Title = "Администратор" },
                    new RoleOption { Code = "user", Title = "Пользователь" }
                };
                RoleCombo.SelectedIndex = 0;
            }

            try
            {
                ReloadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(RootMessage(ex), "Ошибка");
            }
        }

        private void ReloadUsers()
        {
            int? selectedId = (UserCombo.SelectedItem as UserAccount)?.Id;
            List<UserAccount> users = db.GetUsers();
            UsersGrid.ItemsSource = users;

            if (Session.Current != null && Session.Current.IsSuperAdmin)
            {
                List<UserAccount> assignable = users
                    .Where(user => user.RoleCode != "superadmin")
                    .ToList();
                UserCombo.ItemsSource = assignable;
                int index = assignable.FindIndex(user => user.Id == selectedId);
                UserCombo.SelectedIndex = index >= 0 ? index : (assignable.Count > 0 ? 0 : -1);
            }
        }

        private void AssignButton_Click(object sender, RoutedEventArgs e)
        {
            AssignError.Text = string.Empty;
            if (Session.Current == null || !Session.Current.IsSuperAdmin)
            {
                AssignError.Text = "Недостаточно прав.";
                return;
            }

            var account = UserCombo.SelectedItem as UserAccount;
            var role = RoleCombo.SelectedItem as RoleOption;
            if (account == null || role == null)
            {
                AssignError.Text = "Выберите пользователя и роль.";
                return;
            }

            try
            {
                db.SetRole(account.Id, role.Code);
                ReloadUsers();
            }
            catch (Exception ex)
            {
                AssignError.Text = RootMessage(ex);
            }
        }

        private static string RootMessage(Exception ex)
        {
            while (ex.InnerException != null)
            {
                ex = ex.InnerException;
            }

            return ex.Message;
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Session.Current = null;
            var login = new LoginWindow();
            login.Show();
            Close();
        }
    }
}
