using System;
using System.Collections.Generic;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;
using todo.Models;

namespace todo
{
    public class Database
    {
        private static string ConnectionString
        {
            get
            {
                ConnectionStringSettings settings = ConfigurationManager.ConnectionStrings["todo"];
                if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
                {
                    throw new InvalidOperationException("В App.config не задана строка подключения todo.");
                }

                return settings.ConnectionString;
            }
        }

        public UserAccount Login(string login, string password)
        {
            const string sql = @"
SELECT u.id, u.login, u.created_at, r.code, r.title
FROM users u
JOIN roles r ON r.id = u.role_id
WHERE u.login = @login AND u.password_hash = @hash
LIMIT 1;";

            using (var connection = new MySqlConnection(ConnectionString))
            using (var command = new MySqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@login", login.Trim());
                command.Parameters.AddWithValue("@hash", HashPassword(password));
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return ReadUser(reader);
                }
            }
        }

        public List<UserAccount> GetUsers()
        {
            RequireAdmin();

            const string sql = @"
SELECT u.id, u.login, u.created_at, r.code, r.title
FROM users u
JOIN roles r ON r.id = u.role_id
ORDER BY u.id;";

            var users = new List<UserAccount>();
            using (var connection = new MySqlConnection(ConnectionString))
            using (var command = new MySqlCommand(sql, connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(ReadUser(reader));
                    }
                }
            }

            return users;
        }

        public void SetRole(int userId, string roleCode)
        {
            if (Session.Current == null || !Session.Current.IsSuperAdmin)
            {
                throw new InvalidOperationException("Недостаточно прав.");
            }

            if (roleCode != "user" && roleCode != "admin")
            {
                throw new InvalidOperationException("Можно назначить только пользователя или администратора.");
            }

            const string sql = @"
UPDATE users u
JOIN roles current_role ON current_role.id = u.role_id
JOIN roles new_role ON new_role.code = @role
SET u.role_id = new_role.id
WHERE u.id = @id AND current_role.code <> 'superadmin';";

            using (var connection = new MySqlConnection(ConnectionString))
            using (var command = new MySqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@role", roleCode);
                command.Parameters.AddWithValue("@id", userId);
                connection.Open();
                int updated = command.ExecuteNonQuery();
                if (updated == 0)
                {
                    throw new InvalidOperationException(ExplainRoleChangeFailure(connection, userId));
                }
            }
        }

        private static string ExplainRoleChangeFailure(MySqlConnection connection, int userId)
        {
            const string sql = @"
SELECT r.code
FROM users u
JOIN roles r ON r.id = u.role_id
WHERE u.id = @id
LIMIT 1;";

            using (var command = new MySqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@id", userId);
                object code = command.ExecuteScalar();
                if (code == null || code == DBNull.Value)
                {
                    return "Пользователь не найден.";
                }

                if (Convert.ToString(code) == "superadmin")
                {
                    return "Эту учётную запись нельзя изменить.";
                }

                return "Не удалось назначить роль.";
            }
        }

        private static void RequireAdmin()
        {
            if (Session.Current == null || !Session.Current.IsAdmin)
            {
                throw new InvalidOperationException("Недостаточно прав.");
            }
        }

        private static string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                var builder = new StringBuilder(bytes.Length * 2);
                foreach (byte value in bytes)
                {
                    builder.Append(value.ToString("x2"));
                }

                return builder.ToString();
            }
        }

        private static UserAccount ReadUser(MySqlDataReader reader)
        {
            return new UserAccount
            {
                Id = reader.GetInt32("id"),
                Login = reader.GetString("login"),
                CreatedAt = reader.GetDateTime("created_at"),
                RoleCode = reader.GetString("code"),
                RoleTitle = reader.GetString("title")
            };
        }
    }
}
