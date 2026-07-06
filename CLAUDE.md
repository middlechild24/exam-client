# CLAUDE.md

This file provides guidance to Claude Code when working with code in this repository.

## Language Requirement

**中文**: comments, XML docs (`///`), UI text, ViewModel property names
**English**: namespace names, standard .NET conventions, technical infrastructure

## Project Overview

WPF 考试客户端 (.NET Framework 4.8)，供考生登录、候考、答题、交卷、查分。对应后端 Java Spring Boot REST API（`~/workdir/code/河南工考在线考试/testonline-master/trunk/test-system/`）。

## Build & Run

**Windows only** — WPF/.NET Framework 4.8 无法在 macOS 构建。在 Windows VM 的 VS 中打开 `ExamClient.sln`，`msbuild` 或 VS 直接编译。

```bash
# 正常启动（连接后端）
ExamClient.exe

# 离线/Mock 模式（无需后端，直接进入指定页面）
ExamClient.exe --page=Exam
```

后端启动（macOS）：
```bash
cd ~/workdir/code/河南工考在线考试/testonline-master/trunk/test-system
# 详见 RESUME-TASKS.md 环境快速恢复
```

## Architecture

```
MVVM (Model-View-ViewModel) + 简单服务层

ExamClient/
├── Views/          (6 Page)       ← XAML 页面
├── ViewModels/     (6 VM)         ← 页面逻辑 + 状态 + 定时器
├── Models/         (8 Model)      ← DTO + API 响应
├── Services/       (6 Service)    ← HTTP、认证、会话、模拟数据
├── Utils/          (5 工具)       ← 加解密、日志、JSON、HTML
├── Commands/       (1)            ← RelayCommand
└── Converters/     (1)            ← Base64ImageConverter
```

### Page Flow

```
SeatNumber → Login → Waiting → Exam → Result
  (座号)     (登录)   (候考)   (考试)   (成绩)
```

Navigation via `MainWindow.NavigateTo("PageName")` string routing.

### Key Services

| Service | Role |
|---------|------|
| `ApiClient` | HTTP 单例，GET/POST + 重试 + Token 管理 |
| `ApiEndpoints` | 所有 API 端点常量（P1-2 提取） |
| `ExamSession` | 全局状态单例（考生、试卷、倒计时、IP），实现 `IExamSession` 接口支持 DI |
| `AuthService` | JWT Token 持久化 + 过期检查 |
| `MockDataService` | 离线开发数据填充（实例方法，接受 IExamSession） |
| `CameraService` | 摄像头抓拍 + Base64 编码 + 上传 API（P2-3 联调） |
| `ReconnectService` | 断线自动重连（指数退避，P2-2） |
| `ExamNavigationService` | 翻题、跳转、题号板构建（P0-2 从 ExamViewModel 拆分） |
| `ExamSubmissionService` | 答案提交 + 交卷流程（P0-2 拆分） |
| `ExamCountdownService` | 倒计时 + 心跳 + 重连集成（P0-2 拆分） |

### Key ViewModels

| ViewModel | Lines | 职责 |
|-----------|-------|------|
| `ExamViewModel` | ~790 | 答题核心（重构后：委托 3 个服务） |
| `LoginViewModel` | ~450 | 考生登录验证、Token 获取、拍照模式 |
| `WaitingViewModel` | ~565 | 候考等待：试卷获取、倒计时、心跳 |
| `ResultViewModel` | ~457 | 成绩轮询、多科展示、自动返回 |
| `SeatNumberViewModel` | ~300 | 座号获取/保存/轮询 |

## Database

MySQL 8.0+ on `127.0.0.1:3306`, database `testonline`, user `root`, password `dx262105`.

## Encryption

客户端解密试卷密文（`PaperCrypto.cs`）：
- **题干**: AES-128-ECB，密钥在 `App.config` 的 `StemDecryptKey`（Base64）
- **选项/答案**: AES-128-CBC，密钥 `OptionDecryptKey`（明文 `UQXHMqFAeIIG39Gw`）

详细安全分析见项目根目录 `试卷加密安全性分析.md`。

## Key Conventions

- **ViewModel 生命周期**: 实现 `IDisposable`，在 `Dispose()` 中 `_cts?.Cancel()` + 停止所有 `DispatcherTimer`
- **异步命令**: 使用 `RelayCommand` + `async` lambda，通过 `_cts.Token` 支持取消
- **属性变更**: 继承 `ViewModelBase`，使用 `SetProperty(ref field, value)` 自动触发 `PropertyChanged`
- **API 调用**: 通过 `ApiClient.Instance` 单例，所有请求带自动重试
- **Token 管理**: `AuthService.Instance.SaveToken()` → `ApiClient.Instance.SetToken()` 自动设置 Header + Cookie

## Common Pitfalls

- **WPF Frame 导航**: `NavigateTo()` 后需 `RemoveBackEntry()` 清除历史，防止内存泄漏
- **ExamSession 单例**: 现已实现 `IExamSession` 接口，核心路径（ExamViewModel + 3 服务）支持 DI 注入 `new ExamViewModel(nav, session)`。其他 ViewModel 仍使用 `ExamSession.Instance`，渐进迁移中。
- **DispatcherTimer**: 必须在 UI 线程创建，`Dispose()` 中必须 `Stop()`
- **加密密钥明文**: `App.config` 中的密钥在客户端可读，安全依赖"程序包不外泄"
- **macOS 无法编译**: 所有代码修改需在 Windows VM 的 VS 中验证

## Related Projects

- 后端: `~/workdir/code/河南工考在线考试/testonline-master/trunk/test-system/`
- 公共模块: `~/workdir/code/河南工考在线考试/testonline-master/trunk/test-common/`
- 出卷工具: `~/workdir/code/河南工考在线考试/testonline-master/trunk/test-softkey/`
- 加密分析: `试卷加密安全性分析.md`
- 任务恢复: `RESUME-TASKS.md`
