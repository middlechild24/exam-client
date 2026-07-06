using System;
using System.Threading.Tasks;
using ExamClient.Models;

namespace ExamClient.Services
{
    /// <summary>
    /// 系统配置服务 — 获取并缓存系统参数
    /// 对应前端 common.js 中 initsys() 获取 sysobj
    /// </summary>
    public class ConfigService
    {
        private static readonly Lazy<ConfigService> _instance = new Lazy<ConfigService>(() => new ConfigService());
        public static ConfigService Instance => _instance.Value;

        private SystemConfig _config;
        private bool _loaded = false;

        private ConfigService() { }

        /// <summary>
        /// 获取缓存的系统配置（如果未加载则从API获取）
        /// </summary>
        public async Task<SystemConfig> GetConfigAsync()
        {
            if (!_loaded)
            {
                await RefreshConfigAsync();
            }
            return _config;
        }

        /// <summary>
        /// 获取已缓存的配置（可能为null）
        /// </summary>
        public SystemConfig CachedConfig => _config;

        /// <summary>
        /// 刷新系统配置（从API重新获取）
        /// </summary>
        public async Task RefreshConfigAsync()
        {
            _config = await ApiClient.Instance.GetSystemConfig();
            _loaded = _config != null;

            // 同步到 ExamSession
            ExamSession.Instance.SystemConfig = _config;
        }
    }
}
