using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Planning;
using Vexor.Planning.GoalPlanners;

namespace Vexor.Tests;

public sealed class ExecutionPlanComposerTests
{
    private readonly IExecutionPlanComposer _composer = new ExecutionPlanComposer(
    [
        new TrimTimePlanner(),
        new CropFramePlanner(),
        new ResizePlanner(),
        new ReframeSocialPlanner(),
        new ReduceSizePlanner(),
        new ExtractAudioPlanner(),
        new ConvertFormatPlanner(),
        new MuteAudioPlanner(),
        new CreateGifPlanner(),
        new GenerateThumbnailPlanner(),
        new ConcatClipsPlanner(),
        new BurnSubtitlesPlanner(),
        new AttachSubtitlesPlanner(),
        new AddSubtitlesPlanner(),
        new ApplyColorFilterPlanner(),
        new AdvancedFfmpegPlanner()
    ]);

    [Fact]
    public async Task ComposeAsync_BuildsCompoundTrimAndTikTokPlan()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.TrimTime,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["start"] = "00:00:10",
                            ["end"] = "00:00:25"
                        }
                    },
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReframeSocial,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["platform"] = SocialPresetNames.TikTok
                        }
                    }
                ],
                Constraints =
                [
                    new IntentConstraint
                    {
                        Kind = IntentConstraintKinds.Compatibility,
                        Value = SocialPresetNames.TikTok
                    }
                ],
                Output = new OutputTarget
                {
                    Preset = SocialPresetNames.TikTok
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                Width = 1920,
                Height = 1080,
                HasVideo = true,
                HasAudio = true
            });

        Assert.True(result.IsValid);
        Assert.Collection(result.Value!.Steps,
            step => Assert.Equal(IntentGoalKinds.TrimTime, step.GoalKind),
            step => Assert.Equal(IntentGoalKinds.ReframeSocial, step.GoalKind));
        Assert.Contains(result.Value.VideoFilters, filter => filter.Contains("crop=", StringComparison.Ordinal));
        Assert.Contains(result.Value.VideoFilters, filter => filter.Contains("scale=1080:1920", StringComparison.Ordinal));
        Assert.Equal("mp4", result.Value.Output.ContainerFormat);
        Assert.Equal(SocialPresetNames.TikTok, result.Value.Output.Preset);
        Assert.Contains("-ss", result.Value.OutputOptions);
        Assert.Contains("-to", result.Value.OutputOptions);
    }

    [Fact]
    public async Task ComposeAsync_BuildsExtractAudioPlan()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ExtractAudio
                    },
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ConvertFormat,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["format"] = "mp3"
                        }
                    }
                ],
                Output = new OutputTarget
                {
                    ContainerFormat = "mp3"
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                HasAudio = true,
                HasVideo = true
            });

        Assert.True(result.IsValid);
        Assert.Equal("mp3", result.Value!.Output.ContainerFormat);
        Assert.Contains("-vn", result.Value.CodecOptions);
        Assert.Contains("libmp3lame", result.Value.CodecOptions);
    }

    [Fact]
    public async Task ComposeAsync_UsesWhatsappReductionDefaults()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReduceSize
                    }
                ],
                Constraints =
                [
                    new IntentConstraint
                    {
                        Kind = IntentConstraintKinds.Compatibility,
                        Value = SocialPresetNames.Whatsapp
                    }
                ],
                Preferences =
                [
                    new IntentPreference
                    {
                        Kind = IntentPreferenceKinds.Quality,
                        Value = "small"
                    }
                ],
                Output = new OutputTarget
                {
                    Preset = SocialPresetNames.Whatsapp
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                Width = 1920,
                Height = 1080,
                HasVideo = true,
                HasAudio = true
            });

        Assert.True(result.IsValid);
        Assert.Equal("mp4", result.Value!.Output.ContainerFormat);
        Assert.Contains("veryfast", result.Value.CodecOptions);
        Assert.Contains("30", result.Value.CodecOptions);
        Assert.Contains(result.Value.VideoFilters, filter => filter.Contains("1280:720", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ComposeAsync_SkipsApproximateTrimWhenInputDurationAlreadyMatches()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.TrimTime,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["start"] = "00:00:00",
                            ["end"] = "00:00:20",
                            ["approximate"] = "true",
                            ["tolerance_seconds"] = "0.5"
                        }
                    },
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReframeSocial,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["platform"] = SocialPresetNames.TikTok
                        }
                    },
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReduceSize
                    }
                ],
                Constraints =
                [
                    new IntentConstraint
                    {
                        Kind = IntentConstraintKinds.Compatibility,
                        Value = SocialPresetNames.TikTok
                    }
                ],
                Preferences =
                [
                    new IntentPreference
                    {
                        Kind = IntentPreferenceKinds.Quality,
                        Value = "balanced"
                    }
                ],
                Output = new OutputTarget
                {
                    Preset = SocialPresetNames.TikTok
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                Duration = TimeSpan.FromSeconds(20.16d),
                Width = 1920,
                Height = 1080,
                HasVideo = true,
                HasAudio = true
            });

        Assert.True(result.IsValid);
        Assert.DoesNotContain(result.Value!.Steps, step => step.GoalKind == IntentGoalKinds.TrimTime);
        Assert.DoesNotContain("-ss", result.Value.OutputOptions);
        Assert.DoesNotContain("-to", result.Value.OutputOptions);
        Assert.Contains(result.Value.Notes, note => note.Contains("already matches the requested approximate 20-second target", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ComposeAsync_BuildsCleanCompoundPlanForApproximateTikTokRequest()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.TrimTime,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["start"] = "00:00:00",
                            ["end"] = "00:00:20",
                            ["approximate"] = "true",
                            ["tolerance_seconds"] = "0.5"
                        }
                    },
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReframeSocial,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["platform"] = SocialPresetNames.TikTok
                        }
                    },
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReduceSize
                    }
                ],
                Constraints =
                [
                    new IntentConstraint
                    {
                        Kind = IntentConstraintKinds.Compatibility,
                        Value = SocialPresetNames.TikTok
                    }
                ],
                Preferences =
                [
                    new IntentPreference
                    {
                        Kind = IntentPreferenceKinds.Quality,
                        Value = "balanced"
                    }
                ],
                Output = new OutputTarget
                {
                    Preset = SocialPresetNames.TikTok
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                Duration = TimeSpan.FromSeconds(45),
                Width = 1920,
                Height = 1080,
                HasVideo = true,
                HasAudio = true
            });

        Assert.True(result.IsValid);
        Assert.Collection(result.Value!.Steps,
            step => Assert.Equal(IntentGoalKinds.TrimTime, step.GoalKind),
            step => Assert.Equal(IntentGoalKinds.ReframeSocial, step.GoalKind),
            step => Assert.Equal(IntentGoalKinds.ReduceSize, step.GoalKind));
        Assert.Equal(1, result.Value.VideoFilters.Count(filter => filter.Contains("scale=1080:1920", StringComparison.Ordinal)));
        Assert.Equal(1, result.Value.VideoFilters.Count(filter => filter.Contains("crop=", StringComparison.Ordinal)));
        Assert.Equal(1, CountOptionOccurrences(result.Value.CodecOptions, "-preset"));
        Assert.Equal(1, CountOptionOccurrences(result.Value.CodecOptions, "-crf"));
        Assert.Equal(1, CountOptionOccurrences(result.Value.CodecOptions, "-b:a"));
        Assert.Equal(1, CountOptionOccurrences(result.Value.CodecOptions, "-pix_fmt"));
        Assert.Equal("mp4", result.Value.Output.ContainerFormat);
        Assert.Equal(SocialPresetNames.TikTok, result.Value.Output.Preset);
        Assert.Contains("-ss", result.Value.OutputOptions);
        Assert.Contains("-to", result.Value.OutputOptions);
        Assert.Contains(result.Value.Notes, note => note.Contains("TikTok preset selected", StringComparison.Ordinal));
        Assert.Contains(result.Value.Notes, note => note.Contains("Duplicate scale filter removed", StringComparison.Ordinal));
        Assert.Contains(result.Value.Notes, note => note.Contains("Normalized repeated codec options", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ComposeAsync_DeduplicatesRepeatedOutputOptions()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.GenerateThumbnail,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["time"] = "00:00:05"
                        }
                    }
                ],
                Output = new OutputTarget
                {
                    ContainerFormat = "jpg"
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                HasVideo = true
            });

        Assert.True(result.IsValid);
        Assert.Equal(1, CountOptionOccurrences(result.Value!.OutputOptions, "-frames:v"));
    }

    [Fact]
    public async Task ComposeAsync_PrefersPaddingWhenCropSafetyIsHigh()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ReframeSocial,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["platform"] = SocialPresetNames.TikTok
                        }
                    }
                ],
                Preferences =
                [
                    new IntentPreference
                    {
                        Kind = IntentPreferenceKinds.CropSafety,
                        Value = "high"
                    }
                ],
                Constraints =
                [
                    new IntentConstraint
                    {
                        Kind = IntentConstraintKinds.Compatibility,
                        Value = SocialPresetNames.TikTok
                    }
                ],
                Output = new OutputTarget
                {
                    Preset = SocialPresetNames.TikTok
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                Width = 1920,
                Height = 1080,
                HasVideo = true,
                HasAudio = true
            });

        Assert.True(result.IsValid);
        Assert.Contains(result.Value!.VideoFilters, filter => filter.StartsWith("pad=", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Value.VideoFilters, filter => filter.StartsWith("crop=", StringComparison.Ordinal));
        Assert.Contains(result.Value.Notes, note => note.Contains("padding is preferred", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ComposeAsync_BuildsSelectableSubtitleAttachmentPlan()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.AttachSubtitles,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["subtitle_file"] = "captions.srt"
                        }
                    }
                ],
                Output = new OutputTarget
                {
                    ContainerFormat = "mp4"
                }
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                HasAudio = true,
                HasVideo = true
            });

        Assert.True(result.IsValid);
        Assert.Equal(2, result.Value!.Inputs.Count);
        Assert.Equal("captions.srt", result.Value.Inputs[1].Path);
        Assert.Equal(["-map", "0", "-map", "1:0"], result.Value.MapOptions);
        Assert.Contains("mov_text", result.Value.CodecOptions);
    }

    [Fact]
    public async Task ComposeAsync_AppendsAdvancedFfmpegOptions()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.AdvancedFfmpeg,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["global_options"] = "-loglevel error",
                            ["ffmpeg_args"] = "-crf 18 -preset slow -shortest",
                            ["video_filter"] = "eq=contrast=1.1",
                            ["audio_filter"] = "loudnorm"
                        }
                    }
                ]
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                HasAudio = true,
                HasVideo = true
            });

        Assert.True(result.IsValid);
        Assert.Equal(["-hide_banner", "-y", "-loglevel", "error"], result.Value!.GlobalOptions);
        Assert.Contains("eq=contrast=1.1", result.Value.VideoFilters);
        Assert.Contains("loudnorm", result.Value.AudioFilters);
        Assert.Contains("-crf", result.Value.OutputOptions);
        Assert.Contains("18", result.Value.OutputOptions);
        Assert.Contains("-preset", result.Value.OutputOptions);
        Assert.Contains("slow", result.Value.OutputOptions);
        Assert.Contains("-shortest", result.Value.OutputOptions);
    }

    [Fact]
    public async Task ComposeAsync_BuildsSemanticAttachSubtitlePlan()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.AddSubtitles,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["subtitle_file"] = "captions.srt",
                            ["mode"] = "attach",
                            ["language"] = "por"
                        }
                    }
                ]
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                HasAudio = true,
                HasVideo = true
            });

        Assert.True(result.IsValid);
        Assert.Equal(2, result.Value!.Inputs.Count);
        Assert.Contains("-metadata:s:s:0", result.Value.OutputOptions);
        Assert.Contains("language=por", result.Value.OutputOptions);
    }

    [Fact]
    public async Task ComposeAsync_BuildsColorFilterPlan()
    {
        var result = await _composer.ComposeAsync(
            new MediaIntent
            {
                InputPath = "video.mp4",
                Goals =
                [
                    new IntentGoal
                    {
                        Kind = IntentGoalKinds.ApplyColorFilter,
                        Parameters = new Dictionary<string, string?>
                        {
                            ["style"] = "noir"
                        }
                    }
                ]
            },
            new MediaProfile
            {
                InputPath = "video.mp4",
                HasAudio = true,
                HasVideo = true
            });

        Assert.True(result.IsValid);
        Assert.Contains(result.Value!.VideoFilters, filter => filter.Contains("hue=s=0", StringComparison.Ordinal));
        Assert.Contains(result.Value.Notes, note => note.Contains("Color filter", StringComparison.Ordinal));
    }

    private static int CountOptionOccurrences(IReadOnlyList<string> tokens, string option)
    {
        return tokens.Count(token => string.Equals(token, option, StringComparison.OrdinalIgnoreCase));
    }
}
