using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace ExamClient.Utils
{
    /// <summary>
    /// IP地址辅助类 — 获取本机IPv4地址
    /// </summary>
    public static class IpHelper
    {
        /// <summary>
        /// 获取本机IPv4地址（优先返回局域网地址）
        /// </summary>
        public static string GetLocalIpAddress()
        {
            try
            {
                var host = Dns.GetHostEntry(Dns.GetHostName());
                var ip = host.AddressList
                    .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork
                                      && !IPAddress.IsLoopback(a));
                return ip?.ToString() ?? "127.0.0.1";
            }
            catch
            {
                return "127.0.0.1";
            }
        }
    }
}
