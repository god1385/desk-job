using TMPro;
using UnityEngine;

namespace Desk.Core.Hud
{
    public class DayReportRowView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI resultText;

        public void Bind(string title, string result)
        {
            titleText.text = title;
            resultText.text = result;
        }
    }
}
