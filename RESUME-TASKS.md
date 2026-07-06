# Resume Tasks — ExamClient / 考试客户端

> 生成于 2026-06-22。供新会话直接接续使用。
> 详细背景另见：`~/.claude/session-data/2026-06-16-examclient-e2e-session.tmp`

## ✅ 已完成
- **任务 1（加密解密打通）**：题干用 `auth32.dll` 的密码 keyps2 (`rZ@o!FD??J`) 派生 AES 密钥（ECB）加密入库；选项用 `validateKey="UQXHMqFAeIIG39Gw"`（CBC）加密入库。客户端 `App.config` 的 `StemDecryptKey` 已设为 `w5RD6Z2jghfVdqsPaZ67JQ==`，`PaperCrypto` 客户端解密两路均通（Java 自测 ECB/CBC 往返 OK）。重建客户端即可见明文。
  - 工具源码：`/tmp/PaperCrypt.java`（重启后 /tmp 会清空，需重写；逻辑见 session 快照）。
  - 加密后 DB：`tbtesttitle.title/titlertf`（zid 401–500）、`tbfreesel.selpho`（240 行）= 密文。明文备份在 `tbtesttitle_bak_20260614` / `tbfreesel_bak_20260614`。

## ✅ 已完成（2026-06-22 续做任务 12–15）

### 任务 12 — 答题卡按题型从 1 开始顺序展示
- 文件：`ExamClient/ViewModels/ExamViewModel.cs` 的 `BuildQuestionNumbers`。
- 改动：先按题型分组建临时 `List<QuestionNumberItem>`（组内计数器从 1 递增），再用 `OrderBy(n => n.TiHao.PadLeft(4,'0'))` 数值升序填入各 `ObservableCollection`，保证答题卡 1,2,3… 自然顺序（避免字符串序 "1,10,11,2"）。中栏试题随机顺序不变。

### 任务 13 — 下载证件照并确保客户端显示
- 根因：后端 `stuinfo.image` 是 `data:image/jpeg;base64,...` 字符串，WPF 默认 `ImageSourceConverter` 无法解析 → 照片不显示。
- 新增 `ExamClient/Converters/Base64ImageConverter.cs`（支持 data:base64 / 裸 base64 / http / pack / 文件路径；空或异常回退内置默认头像），注册为 App.xaml 全局资源 `Base64ImageConverter`。
- 下载人像（randomuser.me，128×128 JPEG）→ 三处落位：
  - 客户端默认头像：`ExamClient/Assets/default_photo.jpg`（csproj 已加 `<Resource>`，pack URI `pack://application:,,,/Assets/default_photo.jpg`）。
  - 后端运行时读取：`test-system/target/classes/static/student/143.jpg`（zcard=143，非 production 模式 rootPath=`target/classes/static`）。
  - 后端源：`test-system/src/main/resources/static/student/143.jpg`（mvn 构建时复制到 target/classes）。
- `WaitingPage.xaml:64` 与 `ExamPage.xaml` 左栏照片绑定均改用 `Converter={StaticResource Base64ImageConverter}`。
- Mock/离线：student.Image 为空时转换器回退默认头像，照片位始终有图。

### 任务 14 — 表头居中显示试卷名称 + 级别
- VM 增加 `PaperName`（= student.ExamSubject，即试卷/科目名）、`GradeText`（= student.Grade，级别），在 Initialize 中赋值。
- `ExamPage.xaml` 顶部标题栏：移除「科目/工种」徽章，改为居中「PaperName + GradeText 徽章」；右侧保留「已答 x/y」。

### 任务 15 — 左侧信息栏重排 + 动态题型提示
- `ExamPage.xaml` 左栏自上而下：**照片 → 姓名 → 考号 → 座号 → 试题提示 → 倒计时**（移除 工种/等级 行）。
- VM 增加 `QuestionHintText`（= `改题目为{TitleTypeText}，请选择你认为正确的答案！`），在 `CurrentQuestion` setter 中 `OnPropertyChanged` 触发，随翻题动态变化（判断题/单选题/多选题）。
- 照片绑定接任务 13 的 `StudentPhotoUrl`（VM 新增，Initialize 中赋 `student.Image`）。

> ⚠️ 未验证项：WPF/.NET Framework 4.8 客户端无法在 macOS 构建/运行，未做实际编译与运行时验证；需在 Windows 上 `msbuild` 重建客户端确认。后端若需联调照片下发，按下方"环境快速恢复"启动后端即可读到 `static/student/143.jpg`。

## ⏸️ 待办（新会话执行）

（任务 12–15 已完成，暂无新增待办）

## 环境快速恢复（Mac）
- MySQL：`mysql -h 127.0.0.1 -P 3306 -u root -pdx262105 testonline`（开机自启，已在跑）。
- 后端启动（关机后被杀，需重启；/tmp/cp*.txt 已清空，需重建）：
  ```
  cd branches/crow/test-common && mvn install -DskipTests -q
  cd branches/crow/test-system && mvn dependency:build-classpath -Dmdep.outputFile=/tmp/cp.txt -q
  tr ':' '\n' < /tmp/cp.txt | grep -v log4j-slf4j-impl | tr '\n' ':' > /tmp/cp_fixed.txt
  cd branches/crow/test-system && java -Dfile.encoding=UTF-8 -cp "target/classes:src/main/resources/config/libs/arcsoft-sdk-face-3.0.0.0.jar:src/main/resources/config/libs/jpcap.jar:$(cat /tmp/cp_fixed.txt)" com.dx.AppRun
  ```
- 考试窗口每日需重开：`UPDATE tbkemu SET starttime=CONCAT(CURDATE(),' 00:00:00'), endtime=CONCAT(CURDATE(),' 23:00:00');`
- 考生 `143`（座号 143，已绑定 127.0.0.1）。

## 新会话怎么用这份清单
1. 新会话里直接说：**"按 RESUME-TASKS.md 执行任务 12–15"**（文件在项目根目录）。
2. 或 `/resume-session` 加载快照上下文后再说"做任务 12–15"。
