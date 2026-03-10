using Vexor.Conversation;
using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Tests.TestDoubles;

namespace Vexor.Tests;

public sealed class IntentClarifierTests
{
    [Fact]
    public async Task Start_MissingInputForPortugueseTikTokRequest_AsksInPortuguese()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator(
            (state, field) => TemplateClarificationQuestionGenerator.BuildQuestion(state.Language, field)));

        var state = clarifier.Start(new MediaIntent
        {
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
        }, "Quero converter um vídeo para formato TikTok");

        Assert.Equal("pt-BR", state.Language);
        Assert.Single(state.MissingFields);
        Assert.Equal(ConversationFieldIds.InputPath, state.MissingFields[0].FieldId);

        var prompt = await clarifier.GetNextPromptAsync(state);

        Assert.NotNull(prompt);
        Assert.Equal("Qual vídeo você quer usar?", prompt!.Question);
    }

    [Fact]
    public void ApplyAnswer_InputPath_UpdatesIntentAndClearsMissingFields()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, "make this smaller");

        var result = clarifier.ApplyAnswer(
            state,
            new ClarificationPrompt
            {
                Field = state.MissingFields[0],
                Question = "Which video do you want to use?"
            },
            "clips/video.mp4");

        Assert.True(result.IsValid);
        Assert.Equal("clips/video.mp4", result.Value!.CurrentIntent.InputPath);
        Assert.Empty(result.Value.MissingFields);
        Assert.Single(result.Value.PreviousAnswers);
    }

    [Fact]
    public void ApplyAnswer_TrimRange_FillsMissingTimestamps()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.TrimTime
                }
            ]
        }, "trim video.mp4");

        var result = clarifier.ApplyAnswer(
            state,
            new ClarificationPrompt
            {
                Field = state.MissingFields[0],
                Question = "What time range should be trimmed?"
            },
            "from 00:10 to 00:25");

        Assert.True(result.IsValid);
        var trimGoal = Assert.Single(result.Value!.CurrentIntent.Goals);
        Assert.Equal("00:10", trimGoal.Get("start"));
        Assert.Equal("00:25", trimGoal.Get("end"));
    }

    [Fact]
    public void ApplyAnswer_TrimRange_AcceptsImplicitApproximateBeginningDuration()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.TrimTime
                }
            ]
        }, "trim video.mp4");

        var result = clarifier.ApplyAnswer(
            state,
            new ClarificationPrompt
            {
                Field = state.MissingFields[0],
                Question = "What time range should be trimmed?"
            },
            "only the first 20 seconds");

        Assert.True(result.IsValid);
        var trimGoal = Assert.Single(result.Value!.CurrentIntent.Goals);
        Assert.Equal("0", trimGoal.Get("start"));
        Assert.Equal("20", trimGoal.Get("end"));
    }

    [Fact]
    public void Start_AspectRatioOnlyRequest_RequiresCropStrategy()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.AspectRatio,
                    Value = "9:16"
                }
            ],
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ConvertFormat,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["format"] = "mp4"
                    }
                }
            ]
        }, "make this 9:16");

        Assert.Contains(state.MissingFields, field => field.FieldId == ConversationFieldIds.CropStrategy);
    }

    [Fact]
    public void ApplyAnswer_CropStrategy_AddsPadStrategyToCropGoal()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.AspectRatio,
                    Value = "9:16"
                }
            ],
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ConvertFormat,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["format"] = "mp4"
                    }
                }
            ]
        }, "make this 9:16");

        var field = state.MissingFields.First(missing => missing.FieldId == ConversationFieldIds.CropStrategy);
        var result = clarifier.ApplyAnswer(
            state,
            new ClarificationPrompt
            {
                Field = field,
                Question = "Do you want to crop the sides or add padding?"
            },
            "add padding");

        Assert.True(result.IsValid);
        var cropGoal = Assert.Single(result.Value!.CurrentIntent.Goals, goal => goal.Kind == IntentGoalKinds.CropFrame);
        Assert.Equal("9:16", cropGoal.Get("aspect_ratio"));
        Assert.Equal("pad", cropGoal.Get("strategy"));
    }

    [Fact]
    public void Start_MultipleFilesWithoutConcat_RequiresSelection()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "one.mp4",
            InputPaths = ["two.mp4"],
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, "make one of these smaller");

        Assert.Single(state.MissingFields);
        Assert.Equal(ConversationFieldIds.SelectedInputPath, state.MissingFields[0].FieldId);
        Assert.Equal(["one.mp4", "two.mp4"], state.MissingFields[0].Options);
    }

    [Fact]
    public void ApplyAnswer_SelectedInputPath_AcceptsNumericSelection()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "one.mp4",
            InputPaths = ["two.mp4"],
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, "make one of these smaller");

        var result = clarifier.ApplyAnswer(
            state,
            new ClarificationPrompt
            {
                Field = state.MissingFields[0],
                Question = "I found multiple videos. Which one do you want to use?"
            },
            "2");

        Assert.True(result.IsValid);
        Assert.Equal("two.mp4", result.Value!.CurrentIntent.InputPath);
        Assert.Empty(result.Value.CurrentIntent.InputPaths);
    }

    [Fact]
    public void Start_DeduplicatesIdenticalCandidatePathsAndSkipsSelectionQuestion()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "/tmp/video.mp4",
            InputPaths = ["/tmp/video.mp4"],
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, "deixa esse vídeo mais leve");

        Assert.Equal("/tmp/video.mp4", state.CurrentIntent.InputPath);
        Assert.Empty(state.CurrentIntent.InputPaths);
        Assert.DoesNotContain(state.MissingFields, field => field.FieldId == ConversationFieldIds.SelectedInputPath);
    }

    [Fact]
    public void Start_DeduplicatesEquivalentQuotedAndNormalizedPaths()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "\"./clips/video.mp4\"",
            InputPaths = ["clips/./video.mp4"],
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, "make this smaller");

        Assert.Equal("./clips/video.mp4", state.CurrentIntent.InputPath);
        Assert.Empty(state.CurrentIntent.InputPaths);
        Assert.DoesNotContain(state.MissingFields, field => field.FieldId == ConversationFieldIds.SelectedInputPath);
    }

    [Fact]
    public async Task GetNextPromptAsync_AsksNaturalPortugueseQuestionForAmbiguousPlatform()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator(
            (state, field) => TemplateClarificationQuestionGenerator.BuildQuestion(state.Language, field)));

        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4"
        }, "quero deixar esse vídeo vertical tipo tiktok ou reels");

        var platformField = Assert.Single(state.MissingFields, field => field.FieldId == ConversationFieldIds.PlatformPreset);
        var prompt = await clarifier.GetNextPromptAsync(state);

        Assert.NotNull(prompt);
        Assert.Equal(platformField, prompt!.Field);
        Assert.Equal("Você prefere TikTok ou Instagram Reels?", prompt.Question);
    }

    [Fact]
    public void Start_MissingInputAndAmbiguousPlatform_RequestsInputFirst()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["orientation"] = "vertical",
                        ["platform_candidates"] = $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}"
                    }
                }
            ]
        }, "quero deixar esse vídeo vertical tipo reels ou tiktok");

        Assert.Equal(ConversationFieldIds.InputPath, state.MissingFields[0].FieldId);
        Assert.Equal(ConversationFieldIds.PlatformPreset, state.MissingFields[1].FieldId);
    }

    [Fact]
    public void Start_MissingInputAndFlexiblePlatform_OnlyRequestsInput()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["platform"] = SocialPresetNames.TikTok,
                        ["orientation"] = "vertical"
                    }
                }
            ],
            Preferences =
            [
                new IntentPreference
                {
                    Kind = IntentPreferenceKinds.Flexibility,
                    Value = "high"
                }
            ]
        }, "quero deixar esse vídeo vertical tipo reels ou tiktok, tanto faz");

        var missingField = Assert.Single(state.MissingFields);
        Assert.Equal(ConversationFieldIds.InputPath, missingField.FieldId);
    }

    [Fact]
    public void Start_ExplicitInputAndAmbiguousPlatform_OnlyRequestsPlatform()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "/tmp/video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["orientation"] = "vertical",
                        ["platform_candidates"] = $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}"
                    }
                }
            ]
        }, "make /tmp/video.mp4 vertical for reels or tiktok");

        var missingField = Assert.Single(state.MissingFields);
        Assert.Equal(ConversationFieldIds.PlatformPreset, missingField.FieldId);
    }

    [Fact]
    public void ApplyAnswer_InputThenPlatform_ResolvesAmbiguousSocialIntent()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator(
            (state, field) => TemplateClarificationQuestionGenerator.BuildQuestion(state.Language, field)));
        var initialState = clarifier.Start(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["orientation"] = "vertical",
                        ["platform_candidates"] = $"{SocialPresetNames.TikTok}|{SocialPresetNames.InstagramReels}"
                    }
                }
            ]
        }, "make this video vertical for tiktok or reels");

        var inputResult = clarifier.ApplyAnswer(
            initialState,
            new ClarificationPrompt
            {
                Field = initialState.MissingFields[0],
                Question = "Which video do you want to use?"
            },
            "/tmp/video.mp4");

        Assert.True(inputResult.IsValid);
        var platformField = Assert.Single(inputResult.Value!.MissingFields);
        Assert.Equal(ConversationFieldIds.PlatformPreset, platformField.FieldId);

        var platformResult = clarifier.ApplyAnswer(
            inputResult.Value,
            new ClarificationPrompt
            {
                Field = platformField,
                Question = "Do you want TikTok or Instagram Reels?"
            },
            "TikTok");

        Assert.True(platformResult.IsValid);
        Assert.Equal("/tmp/video.mp4", platformResult.Value!.CurrentIntent.InputPath);
        var socialGoal = Assert.Single(platformResult.Value.CurrentIntent.Goals);
        Assert.Equal(SocialPresetNames.TikTok, socialGoal.Get("platform"));
        Assert.Empty(platformResult.Value.MissingFields);
    }

    [Fact]
    public async Task GetNextPromptAsync_AsksNaturalEnglishQuestionForAmbiguousPlatform()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator(
            (state, field) => TemplateClarificationQuestionGenerator.BuildQuestion(state.Language, field)));

        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "/tmp/video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["orientation"] = "vertical",
                        ["platform_candidates"] = $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}"
                    }
                }
            ]
        }, "make /tmp/video.mp4 vertical for reels or tiktok");

        var prompt = await clarifier.GetNextPromptAsync(state);

        Assert.NotNull(prompt);
        Assert.Equal("Do you want Instagram Reels or TikTok?", prompt!.Question);
    }

    [Fact]
    public void Start_GenericSubtitleRequest_DoesNotBlockExecutionWithModeQuestion()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());

        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.AddSubtitles,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["subtitle_file"] = "captions.srt"
                    }
                }
            ]
        }, "quero colocar a legenda captions.srt no video.mp4");

        Assert.DoesNotContain(state.MissingFields, field => field.FieldId == ConversationFieldIds.SubtitleMode);
    }

    [Fact]
    public async Task Start_GenericColorFilterRequest_AsksForStyleOptions()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator(
            (state, field) => TemplateClarificationQuestionGenerator.BuildQuestion(state.Language, field)));

        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ApplyColorFilter
                }
            ]
        }, "quero filtro de cor no video.mp4");

        var field = Assert.Single(state.MissingFields);
        Assert.Equal(ConversationFieldIds.ColorFilterStyle, field.FieldId);
        Assert.Contains("black and white", field.Options);
        var prompt = await clarifier.GetNextPromptAsync(state);
        Assert.Contains("Qual visual de cor", prompt!.Question, StringComparison.Ordinal);
    }

    [Fact]
    public void ApplyAnswer_ColorFilterStyle_FillsSemanticColorGoal()
    {
        var clarifier = new IntentClarifier(new StubClarificationQuestionGenerator());
        var state = clarifier.Start(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ApplyColorFilter
                }
            ]
        }, "add a color filter");

        var result = clarifier.ApplyAnswer(
            state,
            new ClarificationPrompt
            {
                Field = state.MissingFields[0],
                Question = "Which color look do you want?"
            },
            "black and white");

        Assert.True(result.IsValid);
        var goal = Assert.Single(result.Value!.CurrentIntent.Goals);
        Assert.Equal("noir", goal.Get("style"));
    }
}
