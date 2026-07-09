# MP3/M4A 转文字稿功能调研与下一步计划

日期：2026-07-09

## 1. 当前项目定位

当前有效源码项目位于 `E:\录音设备`，不是当前工作目录 `C:\Users\20414\Documents\录音设备`。后者只有空 Git 仓库痕迹，没有源码。

项目是一个 Windows 桌面录音工具：

- 技术栈：.NET 8、Windows Forms、NAudio 2.3.0、xUnit。
- 主程序：`src/RecordingDevice/Program.cs`。
- 主界面：`src/RecordingDevice/MainForm.cs`，纯代码构建 WinForms 布局，没有 Designer 文件。
- 录音核心：`src/RecordingDevice/Audio/*`。
- 可测试核心逻辑：`src/RecordingDevice.Core/*`。
- 测试项目：`tests/RecordingDevice.Core.Tests`。
- 默认发布目录：`dist/录音设备`。
- 默认录音目录：`dist/录音设备/Recordings`。

当前源码没有内置 ASR 或转写功能。`Recordings` 目录中已有若干外部生成的转写 `.txt`，可以作为后续命名习惯参考，但不代表项目已有转写实现。

## 2. 现有关键代码路径

- `src/RecordingDevice/MainForm.cs`
  - 构建录音界面、设备选择、开始/暂停/停止按钮、状态提示。
  - 适合新增 `TabControl`，把现有录音页和新转写页拆开。
- `src/RecordingDevice/Audio/RecordingSession.cs`
  - 停止录音后把临时 WAV 编码为 MP3。
  - 不建议把 ASR 塞进这里，否则录音保存和长耗时模型推理会耦合。
- `src/RecordingDevice.Core/AppPaths.cs`
  - 负责 `Recordings` 输出目录。
  - 后续可扩展转写输出路径规则。
- `src/RecordingDevice.Core/RecordingFileNamer.cs`
  - 负责录音文件命名。
  - 后续可新增 `TranscriptFileNamer`，生成 `.txt` / `.md` 转写文件名。

## 3. Qwen/Qwen3-ASR-0.6B-hf 调研

目标模型：`Qwen/Qwen3-ASR-0.6B-hf`

来源：

- Hugging Face: <https://huggingface.co/Qwen/Qwen3-ASR-0.6B-hf>
- QwenLM GitHub: <https://github.com/QwenLM/Qwen3-ASR>

已确认信息：

- 任务类型：Automatic Speech Recognition。
- 推理库：Transformers。
- 模型格式：Safetensors。
- License：Apache-2.0。
- 模型规模：0.8B params，BF16。
- `model.safetensors` 约 1.56 GB。
- 支持语言：中文、英文等 30 种语言，以及 22 种中文方言/变体。
- 支持模式：离线和流式统一推理。
- 支持长音频，但本地桌面集成仍应做分段和失败恢复。

官方推荐的本地调用方式是 Transformers：

```python
from transformers import AutoProcessor, AutoModelForMultimodalLM

model_id = "Qwen/Qwen3-ASR-0.6B-hf"
processor = AutoProcessor.from_pretrained(model_id)
model = AutoModelForMultimodalLM.from_pretrained(model_id, device_map="auto")

inputs = processor.apply_transcription_request(
    audio="path/to/audio.wav",
    language="Chinese",
).to(model.device, model.dtype)

output_ids = model.generate(**inputs, max_new_tokens=256)
generated_ids = output_ids[:, inputs["input_ids"].shape[1]:]
text = processor.decode(generated_ids, return_format="transcription_only")[0]
```

## 4. 本机环境检测

### .NET

- `C:\Program Files\dotnet\dotnet.exe` 可用。
- SDK：8.0.303。
- WindowsDesktop runtime：8.0.7。
- `dotnet test E:\录音设备\RecordingDevice.sln --configuration Release --no-restore` 通过，18 个测试全部通过。
- `dotnet build E:\录音设备\RecordingDevice.sln --configuration Release --no-restore` 通过。
- 构建存在 `NU1900` 警告，原因是 NuGet 漏洞数据源访问失败；这是既有网络/源访问问题，不是代码错误。

### Python / ASR

- `python` 当前命中 WindowsApps stub，不适合作为项目运行入口。
- 可用 Python：`D:\Anaconda\1\python.exe`，版本 3.12.3。
- 已有 Conda 环境：`base`、`myenv`、`py37_n`、`quant`。
- 这些环境目前都没有 `torch`、`transformers`、`qwen_asr`、`huggingface_hub`、`accelerate`、`soundfile`、`librosa`。
- 建议新建专用环境，例如 `recording-asr`，不要污染已有环境。

### GPU

- GPU：NVIDIA GeForce RTX 4060 Laptop。
- 显存：8GB。
- CUDA driver 显示版本：12.7。
- 当前桌面占用约 2GB 显存。
- 结论：可以优先试跑 0.6B ASR 模型，但不建议第一版做批量并发；长音频必须分段。

### ffmpeg / 音频解码

- `ffmpeg` 当前不在 PATH。
- 由于项目已经依赖 NAudio / Windows Media Foundation，第一版可以优先用 .NET 侧把 MP3/M4A 转为临时 WAV 分段。
- 如果 M4A 兼容性不足，再引入可配置的外部 ffmpeg。

## 5. 推荐功能边界

第一版目标：把本地 MP3/M4A 文件转成 `.txt` 或 `.md` 文字稿，优先中文，兼顾英文。

不建议第一版做：

- 实时边录边转写。
- 多文件批量并发。
- 词级时间戳。
- 自动摘要、润色、纠错。
- 深度集成 vLLM。

建议第一版做：

- 单文件转写。
- 支持 `.mp3`、`.m4a`、`.wav` 输入。
- 输出 `.txt` 或 `.md`。
- 语言提示：中文、自动、英文。
- 进度显示和取消。
- 失败时保留已完成分段结果。
- 输出文件默认放在源音频同目录，或 `Recordings` 下。

## 6. 推荐架构

采用 C# 桌面壳 + Python worker 的方式。

### C# 侧

- 负责 WinForms UI。
- 负责选择音频文件。
- 负责输出格式、语言提示、输出目录配置。
- 负责把 MP3/M4A 解码为临时 WAV。
- 负责按时长切分音频。
- 负责启动 Python worker。
- 负责读取 worker 输出的 JSONL 进度。
- 负责汇总 `.txt` / `.md`。

### Python worker

建议新增类似：

- `tools/asr_worker/transcribe.py`
- `tools/asr_worker/requirements.txt`

worker 职责：

- 加载 `Qwen/Qwen3-ASR-0.6B-hf`。
- 接收音频分段路径和语言提示。
- 输出每段识别结果。
- 使用 JSONL 向 C# 汇报进度和错误。

### 输出格式

TXT：

```text
源文件：20260708_153319_mixed.mp3
模型：Qwen/Qwen3-ASR-0.6B-hf
语言提示：Chinese
生成时间：2026-07-09 23:xx

正文...
```

Markdown：

```markdown
# 20260708_153319_mixed 文字稿

- 源文件：`20260708_153319_mixed.mp3`
- 模型：`Qwen/Qwen3-ASR-0.6B-hf`
- 语言提示：Chinese
- 生成时间：2026-07-09 23:xx

## 文字稿

正文...
```

## 7. UI 设计建议

现有界面是紧凑型桌面工具，不适合大改视觉风格。推荐新增 `TabControl`：

- `录音`
- `转文字稿`

`转文字稿` 页建议字段：

- 音频文件：文本框 + `选择文件` 按钮。
- 输出格式：`TXT` / `Markdown` 下拉或单选。
- 语言提示：`中文` / `自动识别` / `英文`。
- 输出目录：默认同源文件目录，可选 `Recordings`。
- 操作按钮：`开始转写`、`取消`、`打开输出目录`。
- 状态区：当前阶段、进度条、耗时、错误提示。

推荐交互：

- 录音保存完成后，在状态区增加“转文字稿”入口。
- `转文字稿` 页提供“选择最近录音”按钮。
- 转写进行中禁用重复启动。
- 取消时保留已完成分段的临时结果，并明确提示输出是否完整。

## 8. 开源发布前检查

当前项目还不是 Git 仓库。发布 GitHub 前应先做开源卫生检查。

必须排除：

- `bin/`
- `obj/`
- `dist/`
- `.vs/`
- `TestResults/`
- 个人录音文件和已有转写文本

现有 `.gitignore` 已覆盖以上大部分内容：

```gitignore
bin/
obj/
dist/
.vs/
*.user
TestResults/
```

建议新增或确认：

- `README.md`：说明项目用途、功能、构建方式、隐私边界。
- `LICENSE`：建议 MIT 或 Apache-2.0。
- `.editorconfig`：可选，用于统一编码和换行。
- GitHub 仓库描述：强调“本地录音工具 / Windows / NAudio / 后续本地 ASR”。

注意：`dist/录音设备/Recordings` 当前约 490 MB，包含个人录音，不应公开提交。

## 9. 下一步计划

### 第一步：开源仓库准备

1. 选择 GitHub 仓库名。
2. 在 `E:\录音设备` 初始化 Git。
3. 补齐 `README.md`、`LICENSE`。
4. 检查 `.gitignore` 是否确实排除 `dist/Recordings`。
5. 运行 `git status --short`，确认不会提交个人录音和构建产物。
6. 运行 `dotnet test`。
7. 提交初始版本。
8. 创建 GitHub 公开仓库并推送。

### 第二步：ASR 技术验证

1. 新建 Conda 环境 `recording-asr`。
2. 安装 PyTorch、Transformers、Accelerate、音频依赖。
3. 下载并缓存 `Qwen/Qwen3-ASR-0.6B-hf`。
4. 用 1-3 分钟中文 MP3 做单段转写测试。
5. 记录耗时、显存、准确率、失败模式。
6. 决定是否先用 Transformers，还是再评估 `qwen-asr` 包。

### 第三步：正式设计与小步实现

1. 写功能规格文档。
2. 新增转写文件命名和输出格式测试。
3. 新增 Python worker 最小可运行版本。
4. WinForms 新增 `转文字稿` 页。
5. 接入进度、取消和错误处理。
6. 用真实 MP3/M4A 做端到端验证。
