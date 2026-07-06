using System;
using System.IO;
using System.Text.RegularExpressions;

namespace ExamClient.Services
{
    /// <summary>
    /// JWT token 管理服务
    /// 对应前端 common.js 中的 cookie token 管理（addCookie/getCookie/delCookie）
    /// </summary>
    public class AuthService
    {
        private static readonly Lazy<AuthService> _instance = new Lazy<AuthService>(() => new AuthService());
        public static AuthService Instance => _instance.Value;

        private string _token;
        private readonly string _tokenFilePath;

        /// <summary>
        /// token 变更事件
        /// </summary>
        public event Action<string> TokenChanged;

        private AuthService()
        {
            // token 持久化到本地文件（对应前端 cookie）
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var dir = Path.Combine(appData, "ExamClient");
            Directory.CreateDirectory(dir);
            _tokenFilePath = Path.Combine(dir, "token.dat");
            LoadToken();
        }

        /// <summary>
        /// 获取当前 token
        /// </summary>
        public string Token => _token;

        /// <summary>
        /// 是否已登录（有 token）
        /// </summary>
        public bool IsLoggedIn => !string.IsNullOrEmpty(_token);

        /// <summary>
        /// 保存 token（登录成功后调用）
        /// </summary>
        public void SaveToken(string token)
        {
            _token = token;
            ApiClient.Instance.SetToken(token);
            File.WriteAllText(_tokenFilePath, token ?? "");
            TokenChanged?.Invoke(token);
        }

        /// <summary>
        /// 清除 token（退出登录时调用）
        /// </summary>
        public void ClearToken()
        {
            _token = null;
            ApiClient.Instance.ClearToken();
            if (File.Exists(_tokenFilePath))
            {
                File.Delete(_tokenFilePath);
            }
            TokenChanged?.Invoke(null);
        }

        /// <summary>
        /// 从本地文件加载 token
        /// </summary>
        private void LoadToken()
        {
            if (File.Exists(_tokenFilePath))
            {
                _token = File.ReadAllText(_tokenFilePath).Trim();
                if (!string.IsNullOrEmpty(_token))
                {
                    // 检查 token 是否可能过期（简单检查JWT过期时间）
                    if (IsTokenExpired(_token))
                    {
                        _token = null;
                        File.Delete(_tokenFilePath);
                    }
                    else
                    {
                        ApiClient.Instance.SetToken(_token);
                    }
                }
            }
        }

        /// <summary>
        /// 简单检查 JWT 是否过期（不验证签名，仅解析 payload 中的 exp）
        /// JWT token 有效期 4 小时（14400000 毫秒，配置在后端 application.yml）
        /// </summary>
        private bool IsTokenExpired(string token)
        {
            try
            {
                var parts = token.Split('.');
                if (parts.Length < 2) return true;

                // Base64 解码 payload
                var payload = parts[1];
                // 补齐 Base64 padding
                while (payload.Length % 4 != 0) payload += "=";
                var bytes = Convert.FromBase64String(payload.Replace('-', '+').Replace('_', '/'));
                var json = System.Text.Encoding.UTF8.GetString(bytes);

                // 解析 exp 字段
                var match = Regex.Match(json, @"""exp""\s*:\s*(\d+)");
                if (match.Success)
                {
                    var exp = long.Parse(match.Groups[1].Value);
                    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    return now > exp;
                }

                // 没有 exp 字段，使用创建时间 + 4小时判断
                var creationTime = File.GetCreationTime(_tokenFilePath);
                return DateTime.Now > creationTime.AddHours(4);
            }
            catch
            {
                return true;
            }
        }
    }
}
