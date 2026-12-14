using TMPro;
using UnityEngine;

namespace Desk.Core.Actions
{
    public class ActionBusyView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI remainingText;

        private void Awake() => root.SetActive(false);

        /// <summary>
        /// Blocks the school while an extra action is in progress. Time controls stay above the mask.
        /// </summary>
        public void Show(string actionDescription)
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            statusText.text = $"Ваш персонаж занят ({actionDescription})";
        }

        public void SetRemaining(float seconds)
        {
            var total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            remainingText.text = $"Осталось времени: {total / 60:00}:{total % 60:00}";
        }

        public void Hide() => root.SetActive(false);
    }
}
