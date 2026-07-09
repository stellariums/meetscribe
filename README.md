# 听记 / MeetScribe

听记（MeetScribe）是一个面向 Windows 的本地录音工具，当前支持录制电脑声音、麦克风，或同时录制二者并保存为 MP3。项目后续计划加入 MP3/M4A 转文字稿功能，优先支持中文会议、课程和访谈场景。

## 当前功能

- 录制电脑声音。
- 录制麦克风声音。
- 同时录制电脑声音和麦克风，并混合输出。
- 自动保存为 MP3。
- 显示电脑声音和麦克风输入电平。
- 当麦克风输入过低时给出提示。

## 计划功能

- 导入 `.mp3`、`.m4a`、`.wav` 音频文件。
- 使用 `Qwen/Qwen3-ASR-0.6B-hf` 做本地语音识别。
- 输出 `.txt` 或 `.md` 文字稿。
- 优先优化中文，兼顾英文。
- 支持长音频分段、进度显示和失败恢复。

详细调研见：

- [MP3/M4A 转文字稿功能调研与下一步计划](docs/2026-07-09-asr-transcription-research-plan.md)

## 技术栈

- .NET 8
- Windows Forms
- NAudio 2.3.0
- xUnit

## 项目结构

```text
src/
  RecordingDevice/          Windows Forms 应用和录音实现
  RecordingDevice.Core/     可测试的核心规则和路径逻辑
tests/
  RecordingDevice.Core.Tests/
docs/
  调研和计划文档
```

## 构建与测试

在 Windows PowerShell 中运行：

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' restore 'E:\录音设备\RecordingDevice.sln'
& 'C:\Program Files\dotnet\dotnet.exe' test 'E:\录音设备\RecordingDevice.sln' --configuration Release --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' build 'E:\录音设备\RecordingDevice.sln' --configuration Release --no-restore
```

发布到本地目录：

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' publish 'E:\录音设备\src\RecordingDevice\RecordingDevice.csproj' --configuration Release --runtime win-x64 --self-contained false --output 'E:\录音设备\dist\录音设备'
```

## 隐私说明

录音文件默认保存在发布目录旁的 `Recordings` 文件夹中。仓库的 `.gitignore` 会忽略 `dist/`、`bin/`、`obj/` 等构建和输出目录，避免把本地录音、转写稿或构建产物提交到仓库。

## License

MIT License. See [LICENSE](LICENSE).
