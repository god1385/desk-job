using UnityEngine;

namespace Desk.Core.Actions
{
    public class ExtraActionView : MonoBehaviour
    {
        [SerializeField] private ExtraActionButtonView teaButton;
        [SerializeField] private ExtraActionButtonView planningButton;
        [SerializeField] private ExtraActionButtonView gradebookButton;

        public ExtraActionButtonView TeaButton => teaButton;
        public ExtraActionButtonView PlanningButton => planningButton;
        public ExtraActionButtonView GradebookButton => gradebookButton;

        public ExtraActionButtonView GetButton(ExtraActionType type) => type switch
        {
            ExtraActionType.Tea => teaButton,
            ExtraActionType.Planning => planningButton,
            ExtraActionType.Gradebook => gradebookButton,
            _ => teaButton
        };
    }
}
