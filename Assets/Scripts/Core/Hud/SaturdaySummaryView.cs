using Desk.Common.Ui;
using System;
using System.Collections.Generic;
using Desk.Core.Stats;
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
        [SerializeField] private TextMeshProUGUI parentsText;
        [SerializeField] private TextMeshProUGUI administrationText;
        [SerializeField] private TextMeshProUGUI partnersText;
        [SerializeField] private TextMeshProUGUI healthText;
        [SerializeField] private TextMeshProUGUI weekScoreText;
        [SerializeField] private TextMeshProUGUI weekPenaltyText;
        [SerializeField] private TextMeshProUGUI weekRatingText;
        [SerializeField] private TextMeshProUGUI readinessText;
        [SerializeField] private Button continueButton;

        private readonly Subject<Unit> _continueClicked = new();

        public IObservable<Unit> ContinueClicked => _continueClicked;

        private void Awake()
        {
            continueButton.OnClickAsObservable().Subscribe(_ => _continueClicked.OnNext(Unit.Default)).AddTo(this);
            Hide();
        }

        public void Show(
            IReadOnlyList<string> factionLines,
            string health,
            string weekScore,
            string weekPenalty,
            string weekRating,
            string readiness)
        {
            root.SetActive(true);
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
                FactionText(ReputationFactions.DisplayOrder[i]).text = factionLines[i];

            healthText.text = health;
            weekScoreText.text = weekScore;
            weekPenaltyText.text = weekPenalty;
            weekRatingText.text = weekRating;
            readinessText.text = readiness;
            WindowPresentation.PlayIn(root.transform);
        }

        public void Hide()
        {
            WindowPresentation.Reset(root.transform);
            root.SetActive(false);
        }

        private TextMeshProUGUI FactionText(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => colleaguesText,
            ReputationFaction.Parents => parentsText,
            ReputationFaction.Administration => administrationText,
            ReputationFaction.Partners => partnersText,
            _ => studentsText
        };

        private void OnDestroy() => _continueClicked.Dispose();
    }
}
