using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;
using Desk.Core.Time;

namespace Desk.Core.Hud
{
    public class HudView : MonoBehaviour
    {
        [Header("Time")]
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private Image dayPeriodImage;
        [SerializeField] private Sprite morningSprite;
        [SerializeField] private Sprite daySprite;
        [SerializeField] private Sprite nightSprite;

        [Header("Reputation squares (enable 0..N by value)")]
        [SerializeField] private Image[] studentsReputationSquares = new Image[5];
        [SerializeField] private Image[] colleaguesReputationSquares = new Image[5];
        [SerializeField] private Image[] administrationReputationSquares = new Image[5];

        [Header("Teacher")]
        [SerializeField] private Image healthFill;
        [SerializeField] private TextMeshProUGUI dayScoreText;

        [Header("Conflict tracker")]
        [SerializeField] private Transform conflictTrackerRoot;
        [SerializeField] private ConflictTrackerItemView conflictTrackerItemPrefab;

        [Header("NPC panel")]
        [SerializeField] private Transform studentsListRoot;
        [SerializeField] private Transform colleaguesListRoot;
        [SerializeField] private NpcSlotView npcSlotPrefab;

        [Header("Controls")]
        [SerializeField] private Button speedX1Button;
        [SerializeField] private Button speedX2Button;
        [SerializeField] private Button speedX3Button;
        [SerializeField] private Button pauseButton;
        [FormerlySerializedAs("menuButton")]
        [SerializeField] private Button settingsButton;

        private readonly Subject<Unit> _speedX1 = new();
        private readonly Subject<Unit> _speedX2 = new();
        private readonly Subject<Unit> _speedX3 = new();
        private readonly Subject<Unit> _pause = new();
        private readonly Subject<Unit> _settings = new();
        private readonly Subject<int> _conflictTrackerClicked = new();

        public IObservable<Unit> SpeedX1Clicked => _speedX1;
        public IObservable<Unit> SpeedX2Clicked => _speedX2;
        public IObservable<Unit> SpeedX3Clicked => _speedX3;
        public IObservable<Unit> PauseClicked => _pause;
        public IObservable<Unit> SettingsClicked => _settings;
        public IObservable<int> ConflictTrackerClicked => _conflictTrackerClicked;

        private void Awake()
        {
            speedX1Button.OnClickAsObservable().Subscribe(_ => _speedX1.OnNext(Unit.Default)).AddTo(this);
            speedX2Button.OnClickAsObservable().Subscribe(_ => _speedX2.OnNext(Unit.Default)).AddTo(this);
            speedX3Button.OnClickAsObservable().Subscribe(_ => _speedX3.OnNext(Unit.Default)).AddTo(this);
            pauseButton.OnClickAsObservable().Subscribe(_ => _pause.OnNext(Unit.Default)).AddTo(this);
            settingsButton.OnClickAsObservable().Subscribe(_ => _settings.OnNext(Unit.Default)).AddTo(this);
        }

        public void SetTimeLabel(string value) => timeText.text = value;

        public void SetDayPeriod(DayPeriod period) =>
            dayPeriodImage.sprite = period switch
            {
                DayPeriod.Morning => morningSprite,
                DayPeriod.Day => daySprite,
                _ => nightSprite
            };

        public void SetReputationFills(int students, int colleagues, int administration, int maxReputation)
        {
            SetReputationSquares(studentsReputationSquares, students, maxReputation);
            SetReputationSquares(colleaguesReputationSquares, colleagues, maxReputation);
            SetReputationSquares(administrationReputationSquares, administration, maxReputation);
        }

        private static void SetReputationSquares(Image[] squares, int value, int maxReputation)
        {
            var activeCount = Mathf.Clamp(value, 0, Mathf.Min(maxReputation, squares.Length));
            for (var i = 0; i < squares.Length; i++)
                squares[i].enabled = i < activeCount;
        }

        public void SetHealth(int current, int max) =>
            healthFill.fillAmount = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;

        public void SetDayScore(int score) => dayScoreText.text = score.ToString();

        public void SetConflictTracker(IReadOnlyList<string> entries)
        {
            ClearChildren(conflictTrackerRoot, conflictTrackerItemPrefab.gameObject);

            for (var i = 0; i < entries.Count; i++)
            {
                var index = i;
                var item = Instantiate(conflictTrackerItemPrefab, conflictTrackerRoot);
                item.gameObject.SetActive(true);
                item.Bind(entries[i]);
                item.Clicked.Subscribe(_ => _conflictTrackerClicked.OnNext(index)).AddTo(item);
            }
        }

        public void SetNpcLists(
            IReadOnlyList<(Sprite icon, int rating)> students,
            IReadOnlyList<(Sprite icon, int rating)> colleagues)
        {
            FillNpcRoot(studentsListRoot, students);
            FillNpcRoot(colleaguesListRoot, colleagues);
        }

        private void FillNpcRoot(Transform root, IReadOnlyList<(Sprite icon, int rating)> entries)
        {
            ClearChildren(root, npcSlotPrefab.gameObject);

            for (var i = 0; i < entries.Count; i++)
            {
                var slot = Instantiate(npcSlotPrefab, root);
                slot.gameObject.SetActive(true);
                slot.Bind(entries[i].icon, entries[i].rating);
            }
        }

        private static void ClearChildren(Transform root, GameObject prefab)
        {
            for (var i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i);
                if (child.gameObject == prefab)
                    continue;
                Destroy(child.gameObject);
            }
        }

        private void OnDestroy()
        {
            _speedX1.Dispose();
            _speedX2.Dispose();
            _speedX3.Dispose();
            _pause.Dispose();
            _settings.Dispose();
            _conflictTrackerClicked.Dispose();
        }
    }
}
