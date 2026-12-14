using UnityEngine;

namespace Desk.Core.Actions
{
    public class ExtraActionView : MonoBehaviour
    {
        [SerializeField] private ExtraActionButtonView teaButton;
        [SerializeField] private ExtraActionButtonView planningButton;
        [SerializeField] private ExtraActionButtonView gradebookButton;
        [SerializeField] private ExtraActionButtonView feedbackButton;
        [SerializeField] private ExtraActionButtonView phoneCallButton;
        [SerializeField] private ExtraActionButtonView jointEventButton;
        [SerializeField] private ExtraActionButtonView projectPrepButton;

        public ExtraActionButtonView TeaButton => teaButton;
        public ExtraActionButtonView PlanningButton => planningButton;
        public ExtraActionButtonView GradebookButton => gradebookButton;
        public ExtraActionButtonView FeedbackButton => feedbackButton;
        public ExtraActionButtonView PhoneCallButton => phoneCallButton;
        public ExtraActionButtonView JointEventButton => jointEventButton;
        public ExtraActionButtonView ProjectPrepButton => projectPrepButton;

        public ExtraActionButtonView GetButton(ExtraActionType type) => type switch
        {
            ExtraActionType.Tea => teaButton,
            ExtraActionType.Planning => planningButton,
            ExtraActionType.Gradebook => gradebookButton,
            ExtraActionType.Feedback => feedbackButton,
            ExtraActionType.PhoneCall => phoneCallButton,
            ExtraActionType.JointEvent => jointEventButton,
            ExtraActionType.ProjectPrep => projectPrepButton,
            _ => null
        };
    }
}
