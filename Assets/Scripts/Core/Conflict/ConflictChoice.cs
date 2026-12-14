using System;
using System.Collections.Generic;
using Desk.Core.Stats;
using UnityEngine;

namespace Desk.Core.Conflict
{
    [Serializable]
    public class ConflictChoice
    {
        [SerializeField] private string label;
        [SerializeField] private List<StatDelta> consequences = new();
        [SerializeField] private ConflictHelperRequirement helper = new();

        public string Label => label;
        public IReadOnlyList<StatDelta> Consequences => consequences;
        public ConflictHelperRequirement Helper => helper ??= new ConflictHelperRequirement();

        public void SetLabel(string value) => label = value;

        public List<StatDelta> GetConsequencesMutable() => consequences;

        public ConflictHelperRequirement GetHelperMutable() => helper ??= new ConflictHelperRequirement();
    }
}
