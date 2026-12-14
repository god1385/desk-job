using UnityEngine;

namespace Desk.Core.Evening
{
    [CreateAssetMenu(fileName = "EveningAction", menuName = "Desk Job/Evening Action", order = 5)]
    public class EveningActionDefinition : ScriptableObject
    {
        [SerializeField] private EveningActionType type;
        [SerializeField] private string title;
        [SerializeField] [TextArea] private string shortEffect;
        [SerializeField] [TextArea] private string fullDescription;
        [SerializeField] private int tokenCost = 1;
        [SerializeField] private Sprite plaque;

        public EveningActionType Type => type;
        public string Title => title;
        public string ShortEffect => shortEffect;
        public string FullDescription => fullDescription;
        public int TokenCost => tokenCost;
        public Sprite Plaque => plaque;

        public void Set(
            EveningActionType actionType,
            string actionTitle,
            string effect,
            string description,
            int cost,
            Sprite plaqueSprite)
        {
            type = actionType;
            title = actionTitle;
            shortEffect = effect;
            fullDescription = description;
            tokenCost = cost;
            plaque = plaqueSprite;
        }
    }
}
