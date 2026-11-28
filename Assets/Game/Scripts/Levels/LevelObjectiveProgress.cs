using System;
using System.Collections.Generic;
using System.Linq;

namespace Levels
{
    internal sealed class LevelObjectiveProgress
    {
        private readonly List<LevelObjectiveState> _objectives = new();
        private readonly Dictionary<string, LevelObjectiveState> _objectivesById = new(StringComparer.Ordinal);
        private bool _completionWasReported;

        internal LevelObjectiveProgress()
        {
            Objectives = _objectives.AsReadOnly();
        }

        internal event Action<LevelObjectiveState> ProgressChanged;
        internal event Action AllObjectivesCompleted;

        internal IReadOnlyList<LevelObjectiveState> Objectives { get; }
        internal bool HasObjectives => _objectives.Count > 0;
        internal bool AreAllObjectivesCompleted => HasObjectives && _objectives.All(objective => objective.IsComplete);

        internal bool TryRegister(LevelObjectiveDefinition definition)
        {
            if (_objectivesById.ContainsKey(definition.Id))
            {
                return false;
            }

            LevelObjectiveState state = new(definition);
            if (definition.Type == LevelObjectiveType.ReachHelperSkillLevel ||
                definition.Type == LevelObjectiveType.ReachAllHelperSkillsLevel)
            {
                state.AddProgress(1);
            }

            _objectives.Add(state);
            _objectivesById.Add(definition.Id, state);
            return true;
        }

        internal bool ReportReached(string objectiveId)
        {
            if (!TryGetObjective(objectiveId, LevelObjectiveType.ReachTarget, out LevelObjectiveState objective))
            {
                return false;
            }

            if (!objective.Complete())
            {
                return false;
            }

            NotifyProgressChanged(objective);
            return true;
        }

        internal bool AddProgress(
            string objectiveId,
            LevelObjectiveType expectedType,
            int amount)
        {
            return TryGetObjective(objectiveId, expectedType, out LevelObjectiveState objective) &&
                   AddProgress(objective, amount);
        }

        internal bool AddProgress(LevelObjectiveState objective, int amount)
        {
            if (!objective.AddProgress(amount))
            {
                return false;
            }

            NotifyProgressChanged(objective);
            return true;
        }

        private void NotifyProgressChanged(LevelObjectiveState objective)
        {
            ProgressChanged?.Invoke(objective);

            if (_completionWasReported || !AreAllObjectivesCompleted)
            {
                return;
            }

            _completionWasReported = true;
            AllObjectivesCompleted?.Invoke();
        }

        private bool TryGetObjective(
            string objectiveId,
            LevelObjectiveType expectedType,
            out LevelObjectiveState objective)
        {
            if (!string.IsNullOrWhiteSpace(objectiveId) &&
                _objectivesById.TryGetValue(objectiveId, out objective) &&
                objective.Definition.Type == expectedType)
            {
                return true;
            }

            objective = null;
            return false;
        }
    }
}
