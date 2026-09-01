using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Desk.Core.Hud
{
    public class SaturdaySummaryView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI studentsText;
        [SerializeField] private TextMeshProUGUI colleaguesText;
        [SerializeField] private TextMeshProUGUI administrationText;
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI weekScoreText;
        [SerializeField] private Button continueButton;

        private readonly Subject<Unit> _continueClicked = new();

        public IObservable<Unit> ContinueClicked => _continueClicked;

        private void Awake()
        {
            continueButton.OnClickAsObservable().Subscribe(_ => _continueClicked.OnNext(Unit.Default)).AddTo(this);
            Hide();
        }

        public void Show(int students, int colleagues, int administration, int health, int weekScore)
        {
            root.SetActive(true);
            studentsText.text = students.ToString();
            colleaguesText.text = colleagues.ToString();
            administrationText.text = administration.ToString();
            healthText.text = health.ToString();
            weekScoreText.text = weekScore.ToString();
        }

        public void Hide() => root.SetActive(false);

        private void OnDestroy() => _continueClicked.Dispose();
    }
}
