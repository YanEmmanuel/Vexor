using Vexor.Domain.Intent;
using Vexor.Planning;

namespace Vexor.Abstractions;

public interface IGoalPlanner
{
    string GoalKind { get; }

    void Apply(GoalPlannerContext context, IntentGoal goal);
}
