using System.Collections.Generic;
using Desk.Core.Characters;
using Desk.Core.Stats;
using UnityEngine;

namespace Desk.Core.Conflict
{
    public class ConflictParticipantCardData
    {
        public string NpcId { get; }
        public string DisplayName { get; }
        public Sprite Portrait { get; }
        public ParticipantRating Rating { get; }
        public string EffectText { get; }

        public ConflictParticipantCardData(NpcRuntimeState npc, IReadOnlyList<StatDelta> effects)
        {
            NpcId = npc.Definition.Id;
            DisplayName = npc.Definition.DisplayName;
            Portrait = npc.Definition.Portrait;
            Rating = npc.Rating;
            EffectText = StatConsequenceFormatter.Format(effects);
        }
    }
}
