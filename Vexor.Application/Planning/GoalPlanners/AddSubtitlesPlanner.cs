using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;

namespace Vexor.Planning.GoalPlanners;

public sealed class AddSubtitlesPlanner : IGoalPlanner
{
    private readonly BurnSubtitlesPlanner _burnPlanner = new();
    private readonly AttachSubtitlesPlanner _attachPlanner = new();

    public string GoalKind => IntentGoalKinds.AddSubtitles;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var mode = SemanticMediaCatalog.NormalizeSubtitleMode(goal.Get("mode")) ?? SemanticMediaCatalog.SubtitleModeBurn;
        var delegatedGoal = new IntentGoal
        {
            Kind = mode == SemanticMediaCatalog.SubtitleModeAttach
                ? IntentGoalKinds.AttachSubtitles
                : IntentGoalKinds.BurnSubtitles,
            Parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
        };

        delegatedGoal.Parameters["mode"] = mode;

        if (mode == SemanticMediaCatalog.SubtitleModeAttach)
        {
            _attachPlanner.Apply(context, delegatedGoal);
        }
        else
        {
            _burnPlanner.Apply(context, delegatedGoal);
        }
    }
}
