using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ExamClient.Utils;

namespace ExamClient.Services
{
    /// <summary>
    /// 摄像头服务 — 抓拍、验证照采集、Base64 编码
    /// 依赖 AForge.NET (AForge.Video + AForge.Video.DirectShow)
    /// NuGet: Install-Package AForge.Video -Version 2.2.5
    ///        Install-Package AForge.Video.DirectShow -Version 2.2.5
    /// </summary>
    public class CameraService : IDisposable
    {
        // 注意：这些类型来自 AForge.Video.DirectShow
        // private FilterInfoCollection _videoDevices;
        // private VideoCaptureDevice _videoSource;
        private Bitmap _lastFrame;
        private readonly object _lock = new object();
        private bool _isRunning;

        public bool IsRunning => _isRunning;
        public bool HasCamera { get; private set; }

 /// <summary>
        /// 新帧到达事件
        /// </summary>
        public event Action<Bitmap> FrameCaptured;

        /// <summary>
        /// 摄像头错误事件
        /// </summary>
        public event Action<string> CameraError;

        public CameraService()
        {
            DetectCamera();
        }

        /// <summary>
        /// 检测可用摄像头
        /// </summary>
        private void DetectCamera()
        {
            try
            {
                // AForge.NET 实现：
                // _videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
                // HasCamera = _videoDevices.Count > 0;
                HasCamera = false; // 默认无 — 需在 Windows 上安装 AForge.NET 后启用
            }
            catch (Exception ex)
            {
                Logger.Warn("摄像头检测失败: " + ex.Message);
                HasCamera = false;
            }
        }

        /// <summary>
        /// 启动摄像头预览
        /// </summary>
        public void Start()
        {
            if (!HasCamera)
            {
                CameraError?.Invoke("未检测到摄像头设备");
                return;
            }

            try
            {
                // AForge.NET 实现：
                // var device = _videoDevices[0] as FilterInfo;
                // _videoSource = new VideoCaptureDevice(device.MonikerString);
                // _videoSource.NewFrame += (s, e) =>
                // {
                //     lock (_lock)
                //     {
                //         _lastFrame?.Dispose();
                //         _lastFrame = (Bitmap)e.Frame.Clone();
                //     }
                    FrameCaptured?.Invoke(_lastFrame);
                // };
                // _videoSource.Start();
                _isRunning = true;
                Logger.Info("摄像头已启动");
            }
            catch (Exception ex)
            {
                Logger.Error("摄像头启动失败", ex);
                CameraError?.Invoke("摄像头启动失败: " + ex.Message);
            }
        }

        /// <summary>
        /// 停止摄像头
        /// </summary>
        public void Stop()
        {
            try
            {
                // _videoSource?.SignalToStop();
                // _videoSource?.WaitForStop();
                _isRunning = false;

                lock (_lock)
                {
                    _lastFrame?.Dispose();
                    _lastFrame = null;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn("摄像头停止异常: " + ex.Message);
            }
        }

        /// <summary>
        /// 抓拍当前帧并返回 Base64 编码的 JPEG
        /// </summary>
        public string CaptureFrame()
        {
            lock (_lock)
            {
                if (_lastFrame == null) return null;
                return BitmapToBase64(_lastFrame);
            }
        }

        /// <summary>
        /// 同步抓拍当前帧为 Bitmap（用于上传等场景）
        /// </summary>
        public Bitmap CaptureFrameAsBitmap()
        {
            lock (_lock)
            {
                if (_lastFrame == null)
                {
                    CameraError?.Invoke("无可用画面");
                    return null;
                }
                return (Bitmap)_lastFrame.Clone();
            }
        }

        /// <summary>
        /// 将 Bitmap 转为 data:image/jpeg;base64,... 格式
        /// </summary>
        public static string BitmapToBase64(Bitmap bitmap)
        {
            using (var ms = new MemoryStream())
            {
                bitmap.Save(ms, ImageFormat.Jpeg);
                return "data:image/jpeg;base64," + Convert.ToBase64String(ms.ToArray());
            }
        }

        /// <summary>
        /// 拍照并上传到后端（LoginViewModel 调用）
        /// </summary>
        /// <returns>成功返回照片 URL，失败返回 null</returns>
        public async Task<string> TakeAndUploadCatchPhotoAsync(
            string idNum, string examNum, string kemu,
            CancellationToken ct = default)
        {
            var frame = CaptureFrame();
            if (string.IsNullOrEmpty(frame))
            {
                CameraError?.Invoke("抓拍失败：无画面");
                return null;
            }

            try
            {
                var result = await ApiClient.Instance.SaveCatchPhoto(idNum, examNum, frame, kemu, ct);
                if (result != null && result.IsSuccess)
                {
                    var imageUrl = result.Data?["image"]?.ToString();
                    Logger.Info("抓拍上传成功: " + imageUrl);
                    return imageUrl;
                }

                Logger.Warn("抓拍上传失败: " + result?.Message);
                return null;
            }
            catch (Exception ex)
            {
                Logger.Error("抓拍上传异常", ex);
                CameraError?.Invoke("上传失败: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 采集验证照并上传
        /// </summary>
        public async Task<string> TakeAndUploadVerifyPhotoAsync(
            string seatNum, string shouquancode,
            CancellationToken ct = default)
        {
            var frame = CaptureFrame();
            if (string.IsNullOrEmpty(frame))
            {
                CameraError?.Invoke("验证照采集失败：无画面");
                return null;
            }

            try
            {
                var result = await ApiClient.Instance.SaveVerifyPhoto(seatNum, frame, shouquancode, ct);
                if (result != null && result.IsSuccess)
                {
                    var imageUrl = result.Data?["image"]?.ToString();
                    Logger.Info("验证照上传成功: " + imageUrl);
                    return imageUrl;
                }

                Logger.Warn("验证照上传失败: " + result?.Message);
                return null;
            }
            catch (Exception ex)
            {
                Logger.Error("验证照上传异常", ex);
                CameraError?.Invoke("验证照上传失败: " + ex.Message);
                return null;
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
