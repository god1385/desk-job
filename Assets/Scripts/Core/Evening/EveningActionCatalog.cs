using System.Collections.Generic;
using UnityEngine;

namespace Desk.Core.Evening
{
    [CreateAssetMenu(fileName = "EveningActionCatalog", menuName = "Desk Job/Evening Action Catalog", order = 6)]
    public class EveningActionCatalog : ScriptableObject
    {
        [SerializeField] private List<EveningActionDefinition> actions = new();

        public IReadOnlyList<EveningActionDefinition> Actions => actions;

        public EveningActionDefinition Get(EveningActionType type)
        {
            for (var i = 0; i < actions.Count; i++)
            {
                if (actions[i].Type == type)
                    return actions[i];
            }

            return null;
        }

        public void SetActions(List<EveningActionDefinition> list) => actions = list;
    }
}
