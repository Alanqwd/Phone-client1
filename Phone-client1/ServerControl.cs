using Client;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Client
{
    public static class ServerControl
    {
        private static ClientWebSocket _webSocket;
        private const string ServerUrl = "ws://localhost:9000/"; // 🔥 Важна завершающая "/"
        private static readonly SemaphoreSlim _connectionLock = new SemaphoreSlim(1, 1);

        public static bool IsConnected => _webSocket?.State == WebSocketState.Open;

        public static async Task<bool> EnsureConnectedAsync()
        {
            if (IsConnected) return true;

            await _connectionLock.WaitAsync();
            try
            {
                if (IsConnected) return true;

                _webSocket?.Dispose();
                _webSocket = new ClientWebSocket();

                Console.WriteLine($"🔄 Подключение к {ServerUrl}...");
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await _webSocket.ConnectAsync(new Uri(ServerUrl), cts.Token);

                if (_webSocket.State == WebSocketState.Open)
                {
                    Console.WriteLine("✅ Подключено к серверу!");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка подключения: {ex.Message}");
                _webSocket?.Dispose();
                _webSocket = null;
                return false;
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        private static async Task<string> SendRequestAsync(object request)
        {
            if (!await EnsureConnectedAsync())
                throw new Exception("Не удалось подключиться к серверу. Убедитесь, что сервер запущен на порту 9000.");

            string jsonRequest = JsonConvert.SerializeObject(request);
            byte[] requestBytes = Encoding.UTF8.GetBytes(jsonRequest);
            Console.WriteLine($"📤 Запрос: {jsonRequest}");

            await _webSocket.SendAsync(
                new ArraySegment<byte>(requestBytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None);

            // Чтение ответа
            var buffer = new byte[16384];
            var responseBytes = new List<byte>();
            WebSocketReceiveResult result;

            do
            {
                result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    responseBytes.AddRange(new ArraySegment<byte>(buffer, 0, result.Count));
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                    throw new Exception("Сервер закрыл соединение");
                }
            } while (!result.EndOfMessage);

            string response = Encoding.UTF8.GetString(responseBytes.ToArray());
            Console.WriteLine($"📥 Ответ: {response}");
            return response;
        }

        public static async Task<List<Phone>> GetPhones()
        {
            var response = await SendRequestAsync(new { command = "GetPhones" });
            return JsonConvert.DeserializeObject<List<Phone>>(response,
                new JsonSerializerSettings { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        }

        public static async Task<List<Company>> GetCompanies()
        {
            var response = await SendRequestAsync(new { command = "GetCompanies" });
            return JsonConvert.DeserializeObject<List<Company>>(response,
                new JsonSerializerSettings { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
        }

        public static async Task<bool> AddPhone(Phone phone)
        {
            var response = await SendRequestAsync(new { command = "AddPhone", data = phone });
            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(response);
            return result.TryGetValue("success", out var s) && (bool)s;
        }

        public static async Task<bool> UpdatePhone(Phone phone)
        {
            var response = await SendRequestAsync(new { command = "UpdatePhone", data = phone });
            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(response);
            return result.TryGetValue("success", out var s) && (bool)s;
        }

        public static async Task<bool> DeletePhone(int phoneId)
        {
            var response = await SendRequestAsync(new { command = "DeletePhone", data = new { Id = phoneId } });
            var result = JsonConvert.DeserializeObject<Dictionary<string, object>>(response);
            return result.TryGetValue("success", out var s) && (bool)s;
        }

        public static async Task DisconnectAsync()
        {
            await _connectionLock.WaitAsync();
            try
            {
                if (_webSocket?.State == WebSocketState.Open)
                {
                    await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client closing", CancellationToken.None);
                }
            }
            finally
            {
                _webSocket?.Dispose();
                _webSocket = null;
                _connectionLock.Release();
                Console.WriteLine("🔌 Отключено от сервера");
            }
        }
    }
}