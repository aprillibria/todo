using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using todo.Models;

namespace todo
{
    public class WebApiServer
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly Database _db = new Database();
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        private readonly ConcurrentDictionary<string, UserAccount> _tokens = new ConcurrentDictionary<string, UserAccount>();
        private CancellationTokenSource _cts;

        public WebApiServer(string urlPrefix = "http://localhost:5000/api/")
        {
            _listener.Prefixes.Add(urlPrefix);
        }

        public void Start()
        {
            _cts = new CancellationTokenSource();
            _listener.Start();
            Task.Run(() => ListenLoop(_cts.Token));
        }

        public void Stop()
        {
            _cts?.Cancel();
            if (_listener.IsListening)
            {
                _listener.Stop();
            }
        }

        private async Task ListenLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    _ = Task.Run(() => HandleRequest(context));
                }
                catch
                {
                    // Остановка сервера
                }
            }
        }

        private void HandleRequest(HttpListenerContext context)
        {
            var req = context.Request;
            var res = context.Response;

            // Разрешаем запросы из веб-приложений (CORS)
            res.AddHeader("Access-Control-Allow-Origin", "*");
            res.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            res.AddHeader("Access-Control-Allow-Headers", "Content-Type, Authorization");

            if (req.HttpMethod == "OPTIONS")
            {
                res.StatusCode = 200;
                res.Close();
                return;
            }

            try
            {
                string path = req.Url.AbsolutePath.TrimEnd('/').ToLower();

                // 1. POST /api/login — авторизация и получение токена
                if (req.HttpMethod == "POST" && path == "/api/login")
                {
                    var body = ReadBody(req);
                    var data = _json.Deserialize<LoginRequest>(body);
                    var user = _db.Login(data.login, data.password);

                    if (user == null)
                    {
                        SendJson(res, 401, new { error = "Неверный логин или пароль" });
                        return;
                    }

                    string token = Guid.NewGuid().ToString("N");
                    _tokens[token] = user;

                    SendJson(res, 200, new { token, user });
                    return;
                }

                // Проверка токена для остальных маршрутов
                UserAccount currentUser = GetAuthorizedUser(req);
                if (currentUser == null)
                {
                    SendJson(res, 401, new { error = "Требуется авторизация (передайте заголовок Authorization: Bearer <token>)" });
                    return;
                }

                // 2. GET /api/users — список пользователей (только для admin и superadmin)
                if (req.HttpMethod == "GET" && path == "/api/users")
                {
                    var users = _db.GetUsersForApi(currentUser);
                    SendJson(res, 200, users);
                    return;
                }

                // 3. POST /api/users/role — смена роли (только для superadmin)
                if (req.HttpMethod == "POST" && path == "/api/users/role")
                {
                    var body = ReadBody(req);
                    var data = _json.Deserialize<SetRoleRequest>(body);
                    _db.SetRoleForApi(currentUser, data.userId, data.roleCode);
                    SendJson(res, 200, new { message = "Роль успешно обновлена" });
                    return;
                }

                SendJson(res, 404, new { error = "Маршрут не найден" });
            }
            catch (InvalidOperationException ex)
            {
                SendJson(res, 403, new { error = ex.Message });
            }
            catch (Exception ex)
            {
                SendJson(res, 500, new { error = ex.Message });
            }
        }

        private UserAccount GetAuthorizedUser(HttpListenerRequest req)
        {
            string authHeader = req.Headers["Authorization"];
            if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer "))
            {
                string token = authHeader.Substring("Bearer ".Length).Trim();
                if (_tokens.TryGetValue(token, out var user))
                {
                    return user;
                }
            }

            // Если токен не передан (например, запрос из браузера), берем пользователя из активной десктопной сессии
            return Session.Current;
        }

        private static string ReadBody(HttpListenerRequest req)
        {
            using (var reader = new StreamReader(req.InputStream, req.ContentEncoding))
            {
                return reader.ReadToEnd();
            }
        }

        private void SendJson(HttpListenerResponse res, int statusCode, object payload)
        {
            res.StatusCode = statusCode;
            res.ContentType = "application/json; charset=utf-8";
            string jsonString = _json.Serialize(payload);
            byte[] buffer = Encoding.UTF8.GetBytes(jsonString);
            res.ContentLength64 = buffer.Length;
            res.OutputStream.Write(buffer, 0, buffer.Length);
            res.Close();
        }

        private class LoginRequest
        {
            public string login { get; set; }
            public string password { get; set; }
        }

        private class SetRoleRequest
        {
            public int userId { get; set; }
            public string roleCode { get; set; }
        }
    }
}
