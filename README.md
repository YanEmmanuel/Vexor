# Vexor

<div align="center">

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux-2EA44F?style=for-the-badge)
[![License: MIT](https://img.shields.io/badge/license-MIT-1F6FEB?style=for-the-badge)](./LICENSE)
![CI](https://img.shields.io/badge/CI-GitHub%20Actions-2088FF?style=for-the-badge&logo=githubactions&logoColor=white)

Natural-language video editing for FFmpeg workflows, with semantic parsing, clarification, validation, and deterministic planning.

</div>

---

## Overview

Vexor is a .NET CLI that converts plain-language editing requests into an execution plan and FFmpeg command.
It supports both direct command mode and an interactive shell mode:

- `vexor "..."` for one-shot commands.
- `vexor` for an interactive CLI session.

Vexor is designed for high-signal terminal workflows:

- Parse and normalize intent from English and Portuguese requests.
- Clarify missing details in natural language.
- Validate semantic viability and execution readiness before running FFmpeg.
- Produce transparent output: intent, plan, notes, and final command.

---

## Key Capabilities

| Category | Supported Operations |
| --- | --- |
| Format and extraction | `convert_format`, `extract_audio`, `create_gif`, `generate_thumbnail` |
| Temporal edits | `trim_time`, implicit trims (e.g., "first 20 seconds") |
| Framing and social | `crop_frame`, `resize`, `reframe_social` (TikTok, Instagram Reels, YouTube Shorts) |
| Utility edits | `reduce_size`, `mute_audio`, `burn_subtitles`, `attach_subtitles`, `add_subtitles`, `concat_clips` |
| Look and style | `apply_color_filter` with semantic looks like vivid, warm, cool, noir, vintage |
| Advanced escape hatch | `advanced_ffmpeg` directives for raw FFmpeg args, filters, and filter_complex |
| Conversation | Input-path clarification, platform disambiguation, language-aware prompts |

---

## Architecture at a Glance

```text
User Instruction
   |
   v
Hybrid Parser (Rule-based + Embedded LLM)
   |
   v
Semantic Viability Validation
   |
   v
Clarification Flow (if fields missing/ambiguous)
   |
   v
Intent Enrichment + Execution Readiness Validation
   |
   v
Plan Composer -> FFmpeg Command Builder -> Executor
```

Solution projects:

- `Vexor.Core` - domain models and abstractions.
- `Vexor.Application` - parsing, enrichment, validation, conversation, planning.
- `Vexor.Infrastructure` - ffprobe/ffmpeg and embedded model integrations.
- `Vexor.Cli` - interactive terminal UX.
- `Vexor.Tests` - unit and integration-style coverage.

---

## Quick Start

### Prerequisites

- .NET SDK 10.0+
- FFmpeg and FFprobe available in `PATH`

### Build

```bash
dotnet build Vexor.sln
```

### Run (direct mode)

```bash
dotnet run --project ./Vexor.Cli -- "make /tmp/video.mp4 vertical for reels"
```

### Run (interactive CLI mode)

```bash
dotnet run --project ./Vexor.Cli --
```

---

## Usage

```bash
vexor
vexor "<instruction>" [--dry-run] [--yes] [--non-interactive]
```

Examples:

```bash
vexor "cut video.mp4 from 00:10 to 00:25 and make it vertical for TikTok"
vexor "extract audio from video.mp4 and convert it to mp3"
vexor "make video.mp4 smaller and compatible with WhatsApp" --dry-run
vexor "crop video.mp4 to 9:16 and keep quality balanced"
vexor "inject subtitles from captions.srt into video.mp4 as selectable track"
vexor "quero colocar a legenda captions.srt no video.mp4"
vexor "quero filtro de cor no video.mp4"
vexor "process video.mp4 ffmpeg args: -crf 18 -preset slow video filter: eq=contrast=1.15"
```

---

## Interactive UX Notes

- When required fields are missing, Vexor asks targeted clarification questions.
- Option selection uses interactive terminal prompts (arrow-key navigation).
- In non-interactive environments, shell mode is disabled and Vexor fails fast with a clear message.

---

## Testing

Run all tests:

```bash
dotnet test Vexor.Tests/Vexor.Tests.csproj
```

---

## CI

GitHub Actions workflow runs build and tests on:

- Ubuntu (Linux)
- Windows

Workflow file: [`.github/workflows/ci.yml`](./.github/workflows/ci.yml)

---

## License

This project is licensed under the MIT License.
See [LICENSE](./LICENSE) for full text.
