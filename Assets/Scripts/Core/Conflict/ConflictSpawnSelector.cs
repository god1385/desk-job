using System;
using System.Collections.Generic;
using UnityEngine;

namespace Desk.Core.Conflict
{
    public class ConflictSpawnSelector : IConflictSpawnSelector
    {
        private readonly IConflictCatalog _catalog;
        private readonly IConflictCompletionState _completionState;
        private readonly System.Random _random;

        public ConflictSpawnSelector(
            IConflictCatalog catalog,
            IConflictCompletionState completionState,
            int? seed = null)
        {
            _catalog = catalog;
            _completionState = completionState;
            _random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        /// <summary>
        /// Picks the next conflict from the whole case bank. One school week does not split cases by campaign week.
        /// </summary>
        public ConflictDefinition Select(
            SchoolWeekDay day,
            GameTimeOfDay time,
            int campaignWeek,
            Func<ConflictDefinition, bool> accept)
        {
            _ = campaignWeek;
            var conditioned = CollectConditioned(day, time, accept);
            if (conditioned.Count > 0)
                return PickWeighted(conditioned);

            return PickFromChancePool(accept);
        }

        private bool IsAvailable(ConflictDefinition conflict, Func<ConflictDefinition, bool> accept) =>
            accept(conflict) &&
            (!conflict.IsOneShot || !_completionState.IsCompleted(conflict.Id));

        private List<(ConflictDefinition conflict, float weight)> CollectConditioned(
            SchoolWeekDay day,
            GameTimeOfDay time,
            Func<ConflictDefinition, bool> accept)
        {
            var result = new List<(ConflictDefinition, float)>();

            for (var i = 0; i < _catalog.All.Count; i++)
            {
                var conflict = _catalog.All[i];
                if (!IsAvailable(conflict, accept))
                    continue;

                var spawn = conflict.Spawn;
                if (!spawn.UseAppearanceConditions)
                    continue;

                if (!spawn.MatchesConditions(day, time))
                    continue;

                if (spawn.UseConditionAppearChance && _random.NextDouble() > spawn.CycleAppearChance)
                    continue;

                var weight = Mathf.Max(0f, spawn.Weight);
                if (weight <= 0f)
                    continue;

                result.Add((conflict, weight));
            }

            return result;
        }

        private ConflictDefinition PickFromChancePool(Func<ConflictDefinition, bool> accept)
        {
            var candidates = new List<ConflictDefinition>();

            for (var i = 0; i < _catalog.All.Count; i++)
            {
                var conflict = _catalog.All[i];
                if (!IsAvailable(conflict, accept))
                    continue;

                if (conflict.Spawn.UseAppearanceConditions)
                    continue;

                if (_random.NextDouble() <= conflict.Spawn.CycleAppearChance)
                    candidates.Add(conflict);
            }

            if (candidates.Count == 0)
                return null;

            return candidates[_random.Next(candidates.Count)];
        }

        private ConflictDefinition PickWeighted(List<(ConflictDefinition conflict, float weight)> entries)
        {
            var total = 0f;
            for (var i = 0; i < entries.Count; i++)
                total += entries[i].weight;

            var roll = (float)_random.NextDouble() * total;
            var cumulative = 0f;

            for (var i = 0; i < entries.Count; i++)
            {
                cumulative += entries[i].weight;
                if (roll <= cumulative)
                    return entries[i].conflict;
            }

            return entries[^1].conflict;
        }
    }
}
