using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;

namespace Vexor.Planning.GoalPlanners;

public sealed class ApplyColorFilterPlanner : IGoalPlanner
{
    public string GoalKind => IntentGoalKinds.ApplyColorFilter;

    public void Apply(GoalPlannerContext context, IntentGoal goal)
    {
        var style = SemanticMediaCatalog.NormalizeColorStyle(goal.Get("style")) ?? SemanticMediaCatalog.ColorStyleVivid;
        var filter = SemanticMediaCatalog.GetColorFilterExpression(style);

        if (string.IsNullOrWhiteSpace(filter))
        {
            return;
        }

        context.AddVideoFilter(filter);
        context.AddOutputTag(style);
        context.AddNote($"Color filter '{SemanticMediaCatalog.GetColorFilterDisplayName(style)}' uses FFmpeg filters: {filter}.");
        context.AddStep(GoalKind, "Apply color filter", SemanticMediaCatalog.GetColorFilterSummary(style));
    }
}
