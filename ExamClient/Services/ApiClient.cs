using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ExamClient.Models;
using ExamClient.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ExamClient.Services
{
    /// <summary>
    /// HTTP API 通信封装 — 单例模式
    /// </summary>
    public class ApiClient
    {
        private static readonly Lazy<ApiClient> _instance = new Lazy<ApiClient>(() => new ApiClient());
        public static ApiClient Instance => _instance.Value;

        private HttpClient _httpClient;
        private string _baseUrl;
        private int _retryCount = 1;

        private ApiClient() { }

        /// <summary>
        /// 初始化 — 设置后端API地址
        /// </summary>
        public void Initialize(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            var timeout = int.TryParse(ConfigurationManager.AppSettings["RequestTimeout"], out int t) ? t : 30;

            // 设置连接池大小，默认提升到10个并发连接
            ServicePointManager.DefaultConnectionLimit = 10;
            // 启用 TCP Keep-Alive 减少连接重建
            ServicePointManager.FindServicePoint(new Uri(_baseUrl)).SetTcpKeepAlive(true, 30000, 5000);

            var handler = new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
                UseCookies = false
            };

            _httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri(_baseUrl + "/"),
                Timeout = TimeSpan.FromSeconds(timeout)
            };

            _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
            _httpClient.DefaultRequestHeaders.Connection.Add("keep-alive");

            if (int.TryParse(ConfigurationManager.AppSettings["RetryCount"], out int retry))
            {
                _retryCount = Math.Max(0, Math.Min(retry, 3));
            }
        }

        /// <summary>
        /// 设置认证 token（同时设置 Header 和 Cookie，后端 saveLoginIP 从 Cookie 读取 dxtoken）
        /// </summary>
        public void SetToken(string token)
        {
            if (_httpClient == null) return;
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
            _httpClient.DefaultRequestHeaders.Remove("token");
            _httpClient.DefaultRequestHeaders.Remove("Cookie");

            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);
                _httpClient.DefaultRequestHeaders.Add("token", token);
                // 后端部分接口（如 saveLoginIP）从 Cookie 中读取 dxtoken
                _httpClient.DefaultRequestHeaders.Add("Cookie", "dxtoken=" + token);
            }
        }

        /// <summary>
        /// 清除认证 token
        /// </summary>
        public void ClearToken()
        {
            _httpClient?.DefaultRequestHeaders.Remove("Authorization");
            _httpClient?.DefaultRequestHeaders.Remove("token");
            _httpClient?.DefaultRequestHeaders.Remove("Cookie");
        }

        #region 核心请求方法

        /// <summary>
        /// GET 请求，返回解析后的响应（带重试）
        /// </summary>
        public async Task<T> GetAsync<T>(string path, CancellationToken ct = default) where T : class
        {
            Exception lastEx = null;
            for (int i = 0; i <= _retryCount; i++)
            {
                try
                {
                    var response = await _httpClient.GetAsync(path, ct);
                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonHelper.FromJson<T>(json);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (TaskCanceledException ex)
                {
                    lastEx = ex;
                    Logger.Warn("请求超时: GET " + path + (i < _retryCount ? "，准备重试" : ""));
                }
                catch (HttpRequestException ex)
                {
                    lastEx = ex;
                    Logger.Warn("网络异常: GET " + path + (i < _retryCount ? "，准备重试" : ""));
                }
            }
            Logger.Error("GET请求最终失败: " + path, lastEx);
            throw new ApiException("请求超时或网络异常，请检查网络连接", lastEx);
        }

        /// <summary>
        /// GET 请求（带查询参数），返回原始 JObject（带重试）
        /// </summary>
        public async Task<JObject> GetAsync(string path, Dictionary<string, string> queryParams = null, CancellationToken ct = default)
        {
            Exception lastEx = null;
            for (int i = 0; i <= _retryCount; i++)
            {
                try
                {
                    var url = path;
                    if (queryParams != null && queryParams.Count > 0)
                    {
                        var pairs = new List<string>();
                        foreach (var kv in queryParams)
                        {
                            pairs.Add(Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value ?? ""));
                        }
                        url = path + "?" + string.Join("&", pairs);
                    }
                    var response = await _httpClient.GetAsync(url, ct);
                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    return JObject.Parse(json);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (TaskCanceledException ex)
                {
                    lastEx = ex;
                    Logger.Warn("请求超时: GET " + path + (i < _retryCount ? "，准备重试" : ""));
                }
                catch (HttpRequestException ex)
                {
                    lastEx = ex;
                    Logger.Warn("网络异常: GET " + path + (i < _retryCount ? "，准备重试" : ""));
                }
            }
            Logger.Error("GET请求最终失败: " + path, lastEx);
            throw new ApiException("请求超时或网络异常，请检查网络连接", lastEx);
        }

        /// <summary>
        /// POST 请求（form表单数据），返回解析后的响应（带重试）
        /// </summary>
        public async Task<T> PostAsync<T>(string path, Dictionary<string, string> data = null, CancellationToken ct = default) where T : class
        {
            Exception lastEx = null;
            for (int i = 0; i <= _retryCount; i++)
            {
                try
                {
                    var content = data != null ? new FormUrlEncodedContent(data) : null;
                    var response = content != null
                        ? await _httpClient.PostAsync(path, content, ct)
                        : await _httpClient.PostAsync(path, null, ct);

                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonHelper.FromJson<T>(json);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (TaskCanceledException ex)
                {
                    lastEx = ex;
                    Logger.Warn("请求超时: POST " + path + (i < _retryCount ? "，准备重试" : ""));
                }
                catch (HttpRequestException ex)
                {
                    lastEx = ex;
                    Logger.Warn("网络异常: POST " + path + (i < _retryCount ? "，准备重试" : ""));
                }
            }
            Logger.Error("POST请求最终失败: " + path, lastEx);
            throw new ApiException("请求超时或网络异常，请检查网络连接", lastEx);
        }

        /// <summary>
        /// POST 请求（form表单数据），返回原始 JObject（带重试）
        /// </summary>
        public async Task<JObject> PostAsync(string path, Dictionary<string, string> data = null, CancellationToken ct = default)
        {
            Exception lastEx = null;
            for (int i = 0; i <= _retryCount; i++)
            {
                try
                {
                    var content = data != null ? new FormUrlEncodedContent(data) : null;
                    var response = content != null
                        ? await _httpClient.PostAsync(path, content, ct)
                        : await _httpClient.PostAsync(path, null, ct);

                    response.EnsureSuccessStatusCode();
                    var json = await response.Content.ReadAsStringAsync();
                    return JObject.Parse(json);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (TaskCanceledException ex)
                {
                    lastEx = ex;
                    Logger.Warn("请求超时: POST " + path + (i < _retryCount ? "，准备重试" : ""));
                }
                catch (HttpRequestException ex)
                {
                    lastEx = ex;
                    Logger.Warn("网络异常: POST " + path + (i < _retryCount ? "，准备重试" : ""));
                }
            }
            Logger.Error("POST请求最终失败: " + path, lastEx);
            throw new ApiException("请求超时或网络异常，请检查网络连接", lastEx);
        }

        #endregion

        #region 业务 API 封装

        /// <summary>
        /// 获取系统配置参数
        /// GET /reception/getSystemParamater
        /// </summary>
        public async Task<SystemConfig> GetSystemConfig(CancellationToken ct = default)
        {
            var resp = await GetAsync<ApiResponse<SystemConfig>>(ApiEndpoints.GetSystemParameter, ct);
            return resp.Data;
        }

        /// <summary>
        /// 获取座号（根据本机IP）
        /// GET /reception/getSeatnum
        /// </summary>
        public async Task<ApiResponse<SeatInfo>> GetSeatNumber(CancellationToken ct = default)
        {
            return await GetAsync<ApiResponse<SeatInfo>>(ApiEndpoints.GetSeatNumber, ct);
        }

        /// <summary>
        /// 保存座号
        /// POST /reception/saveBigSeatnum
        /// </summary>
        public async Task<ApiResponse> SaveSeatNumber(string seatNum, CancellationToken ct = default)
        {
            return await PostAsync<ApiResponse>(ApiEndpoints.SaveSeatNumber,
                new Dictionary<string, string> { { "seatnum", seatNum } }, ct);
        }

        /// <summary>
        /// 获取考生基本信息（根据IP→座号→考生）
        /// GET /reception/getStuname
        /// </summary>
        public async Task<ApiResponse<StudentBasicInfo>> GetStudentName(CancellationToken ct = default)
        {
            return await GetAsync<ApiResponse<StudentBasicInfo>>(ApiEndpoints.GetStudentName, ct);
        }

        /// <summary>
        /// 考生登录验证
        /// GET /reception/getStuDetailInfo?zcard=&znumber=&seatnum=
        /// </summary>
        public async Task<JObject> GetStudentDetailInfo(string zcard, string znumber, string seatnum, CancellationToken ct = default)
        {
            return await GetAsync(ApiEndpoints.GetStudentDetailInfo,
                new Dictionary<string, string>
                {
                    { "zcard", zcard },
                    { "znumber", znumber },
                    { "seatnum", seatnum }
                }, ct);
        }

        /// <summary>
        /// 保存登录IP
        /// POST /reception/saveLoginIP
        /// </summary>
        public async Task<JObject> SaveLoginIP(string idNum, string examNum, string seatNum, CancellationToken ct = default)
        {
            return await PostAsync(ApiEndpoints.SaveLoginIp,
                new Dictionary<string, string>
                {
                    { "idnum", idNum },
                    { "examNum", examNum },
                    { "seatnum", seatNum }
                }, ct);
        }

        /// <summary>
        /// 重复登录处理
        /// GET /reception/dealLoginAgain
        /// </summary>
        public async Task<LoginAgainResponse> DealLoginAgain(CancellationToken ct = default)
        {
            return await GetAsync<LoginAgainResponse>(ApiEndpoints.DealLoginAgain, ct);
        }

        /// <summary>
        /// 获取试卷信息
        /// POST /reception/getPaperInfo
        /// </summary>
        public async Task<PaperApiResponse> GetPaperInfo(CancellationToken ct = default)
        {
            return await PostAsync<PaperApiResponse>(ApiEndpoints.GetPaperInfo, null, ct);
        }

        /// <summary>
        /// 记录开始考试时间
        /// POST /reception/saveStartKsTime
        /// </summary>
        public async Task<JObject> SaveStartExamTime(string kemu, CancellationToken ct = default)
        {
            return await PostAsync(ApiEndpoints.SaveStartExamTime,
                new Dictionary<string, string> { { "kemu", kemu } }, ct);
        }

        /// <summary>
        /// 心跳/联机时间同步
        /// POST /reception/pushOnlineTime
        /// </summary>
        public async Task<HeartbeatResponse> PushOnlineTime(string stuId, string workType, string linkPage = "", CancellationToken ct = default)
        {
            var data = new Dictionary<string, string>
            {
                { "stuid", stuId },
                { "worktype", workType }
            };
            if (!string.IsNullOrEmpty(linkPage))
            {
                data["linkpage"] = linkPage;
            }
            return await PostAsync<HeartbeatResponse>(ApiEndpoints.PushOnlineTime, data, ct);
        }

        /// <summary>
        /// 提交单题答案
        /// POST /reception/pushExamAnswer
        /// </summary>
        public async Task<ApiResponse> PushExamAnswer(string stuId, string proId, string stuAns,
            string ipAddress, string paperId, string tx, CancellationToken ct = default)
        {
            return await PostAsync<ApiResponse>(ApiEndpoints.PushExamAnswer,
                new Dictionary<string, string>
                {
                    { "stuid", stuId },
                    { "proid", proId },
                    { "stuans", stuAns },
                    { "ipaddress", ipAddress },
                    { "paperid", paperId },
                    { "tx", tx }
                }, ct);
        }

        /// <summary>
        /// 交卷
        /// POST /reception/pushExamPaper
        /// </summary>
        public async Task<ApiResponse> PushExamPaper(string stuId, string paperId, CancellationToken ct = default)
        {
            return await PostAsync<ApiResponse>(ApiEndpoints.PushExamPaper,
                new Dictionary<string, string>
                {
                    { "stuid", stuId },
                    { "paperid", paperId }
                }, ct);
        }

        /// <summary>
        /// 获取考试成绩
        /// GET /reception/getExamPoint
        /// </summary>
        public async Task<ScoreApiResponse> GetExamPoint(CancellationToken ct = default)
        {
            return await GetAsync<ScoreApiResponse>(ApiEndpoints.GetExamPoint, ct);
        }

        /// <summary>
        /// 保存抓拍照片
        /// POST /photo/saveCatchphos
        /// </summary>
        public async Task<ApiResponse> SaveCatchPhoto(string idNum, string examNum, string imageDataUrl, string kemu, CancellationToken ct = default)
        {
            return await PostAsync<ApiResponse>(ApiEndpoints.SaveCatchPhoto,
                new Dictionary<string, string>
                {
                    { "idnum", idNum },
                    { "examnum", examNum },
                    { "imageDataUrl", imageDataUrl },
                    { "kemu", kemu }
                }, ct);
        }

        /// <summary>
        /// 保存登录验证照片
        /// POST /photo/saveTakephos2
        /// </summary>
        public async Task<ApiResponse> SaveVerifyPhoto(string seatNum, string imageDataUrl, string shouquancode, CancellationToken ct = default)
        {
            return await PostAsync<ApiResponse>(ApiEndpoints.SaveVerifyPhoto,
                new Dictionary<string, string>
                {
                    { "seatnum", seatNum },
                    { "imageDataUrl", imageDataUrl },
                    { "shouquancode", shouquancode }
                }, ct);
        }

        /// <summary>
        /// 检查测试模式
        /// POST /reception/checkTestMoshi
        /// </summary>
        public async Task<ApiResponse> CheckTestMode(CancellationToken ct = default)
        {
            return await PostAsync<ApiResponse>(ApiEndpoints.CheckTestMode, null, ct);
        }

        /// <summary>
        /// 获取 JWT token（登录验证后调用）
        /// POST /dx/auth
        /// </summary>
        public async Task<TokenResponse> GetAuthToken(string zcard, string stuid, CancellationToken ct = default)
        {
            var result = await PostAsync(ApiEndpoints.GetAuthToken,
                new Dictionary<string, string>
                {
                    { "zcard", zcard },
                    { "stuid", stuid }
                }, ct);
            if (result != null && result["token"] != null)
            {
                return new TokenResponse
                {
                    Token = result["token"].ToString()
                };
            }
            return null;
        }

        #endregion
    }

    /// <summary>
    /// API通信自定义异常 — 保留原始异常链
    /// </summary>
    public class ApiException : Exception
    {
        public ApiException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
