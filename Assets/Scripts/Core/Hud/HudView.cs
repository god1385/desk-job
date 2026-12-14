using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using Desk.Core.Stats;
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
        [SerializeField] private WeekDayCaption[] dayCaptions;

        [Header("Reputation squares (enable 0..N by value)")]
        [SerializeField] private Image[] studentsReputationSquares = new Image[5];
        [SerializeField] private Image[] colleaguesReputationSquares = new Image[5];
        [SerializeField] private Image[] parentsReputationSquares = new Image[5];
        [SerializeField] private Image[] administrationReputationSquares = new Image[5];
        [SerializeField] private Image[] partnersReputationSquares = new Image[5];

        [Header("Teacher")]
        [SerializeField] private Slider healthSlider;
        [SerializeField] private RectTransform healthKnob;
        [SerializeField] private TextMeshProUGUI dayScoreText;
        [SerializeField] private TextMeshProUGUI readinessText;

        [Header("Conflict tracker")]
        [SerializeField] private Transform conflictTrackerRoot;
        [SerializeField] private ConflictTrackerItemView conflictTrackerItemPrefab;

        [Header("NPC panel")]
        [SerializeField] private Transform studentsListRoot;
        [SerializeField] private Transform colleaguesListRoot;
        [SerializeField] private Transform parentsListRoot;
        [SerializeField] private Transform administrationListRoot;
        [SerializeField] private Transform partnersListRoot;
        [SerializeField] private NpcSlotView npcSlotPrefab;
        [SerializeField] private Button studentsTabButton;
        [SerializeField] private Button colleaguesTabButton;
        [SerializeField] private Button parentsTabButton;
        [SerializeField] private Button administrationTabButton;
        [SerializeField] private Button partnersTabButton;
        [SerializeField] private GameObject studentsPanel;
        [SerializeField] private GameObject colleaguesPanel;
        [SerializeField] private GameObject parentsPanel;
        [SerializeField] private GameObject administrationPanel;
        [SerializeField] private GameObject partnersPanel;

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
        private readonly Subject<CharacterKind> _subjectTabClicked = new();
        private readonly Dictionary<ReputationFaction, List<NpcSlotView>> _spawnedSlots = new();
        private readonly List<ConflictTrackerItemView> _trackerItems = new();
        private bool _tabsBound;

        private static readonly Color PositiveSquareColor = new(0.95f, 0.93f, 0.86f, 1f);
        private static readonly Color NegativeSquareColor = new(0.86f, 0.28f, 0.28f, 1f);

        public IObservable<Unit> SpeedX1Clicked => _speedX1;
        public IObservable<Unit> SpeedX2Clicked => _speedX2;
        public IObservable<Unit> SpeedX3Clicked => _speedX3;
        public IObservable<Unit> PauseClicked => _pause;
        public IObservable<Unit> SettingsClicked => _settings;
        public IObservable<int> ConflictTrackerClicked => _conflictTrackerClicked;
        public IObservable<CharacterKind> SubjectTabClicked => _subjectTabClicked;

        private void Awake()
        {
            WireExistingPanels();
            BindExistingTabs();
            readinessText.gameObject.SetActive(false);
            dayScoreText.transform.parent.gameObject.SetActive(false);
            speedX1Button.OnClickAsObservable().Subscribe(_ => _speedX1.OnNext(Unit.Default)).AddTo(this);
            speedX2Button.OnClickAsObservable().Subscribe(_ => _speedX2.OnNext(Unit.Default)).AddTo(this);
            speedX3Button.OnClickAsObservable().Subscribe(_ => _speedX3.OnNext(Unit.Default)).AddTo(this);
            pauseButton.OnClickAsObservable().Subscribe(_ => _pause.OnNext(Unit.Default)).AddTo(this);
            settingsButton.OnClickAsObservable().Subscribe(_ => _settings.OnNext(Unit.Default)).AddTo(this);
        }

        public void SetTimeLabel(string value)
        {
            if (timeText.text == value)
                return;

            timeText.text = value;
        }

        public string DayShortName(SchoolWeekDay day)
        {
            for (var i = 0; i < dayCaptions.Length; i++)
            {
                if (dayCaptions[i].Day == day)
                    return dayCaptions[i].ShortName;
            }

            return string.Empty;
        }

        public void SetDayPeriod(DayPeriod period)
        {
            var sprite = period switch
            {
                DayPeriod.Morning => morningSprite,
                DayPeriod.Day => daySprite,
                _ => nightSprite
            };

            if (dayPeriodImage.sprite == sprite)
                return;

            dayPeriodImage.sprite = sprite;
        }

        public void SetReputation(ReputationFaction faction, int value, int maxReputation) =>
            SetReputationSquares(Squares(faction), value, maxReputation);

        private void SetReputationSquares(Image[] squares, int value, int maxReputation)
        {
            if (squares == null || squares.Length == 0)
                return;

            var shown = Mathf.Clamp(Mathf.Abs(value), 0, Mathf.Min(maxReputation, squares.Length));
            for (var i = 0; i < squares.Length; i++)
            {
                var image = squares[i];
                if (image == null)
                    continue;

                image.enabled = i < shown;
                image.color = value < 0 ? NegativeSquareColor : PositiveSquareColor;
            }
        }

        public void SetHealth(int current, int max)
        {
            var safeMax = Mathf.Max(1, max);
            healthSlider.minValue = 0f;
            healthSlider.maxValue = safeMax;
            healthSlider.wholeNumbers = true;
            healthSlider.interactable = false;
            healthSlider.SetValueWithoutNotify(Mathf.Clamp(current, 0, safeMax));
        }

        public void SetSpeedHighlight(GameSpeed speed)
        {
            SetPressed(speedX1Button, speed == GameSpeed.X1);
            SetPressed(speedX2Button, speed == GameSpeed.X2);
            SetPressed(speedX3Button, speed == GameSpeed.X3);
        }

        public void SetPauseHighlight(bool paused) => SetPressed(pauseButton, paused);

        private readonly Dictionary<Button, Sprite> _speedIdle = new();

        private void SetPressed(Button button, bool pressed)
        {
            button.transform.localScale = Vector3.one;
            var image = button.image;
            if (!_speedIdle.ContainsKey(button))
                _speedIdle[button] = image.sprite;

            image.color = Color.white;
            var active = button.spriteState.highlightedSprite;
            image.sprite = pressed && active != null ? active : _speedIdle[button];
            button.enabled = false;
            button.enabled = true;
        }

        public void SetConflictTracker(IReadOnlyList<string> entries)
        {
            while (_trackerItems.Count > entries.Count)
            {
                var last = _trackerItems.Count - 1;
                var item = _trackerItems[last];
                _trackerItems.RemoveAt(last);
                Destroy(item.gameObject);
            }

            for (var i = _trackerItems.Count; i < entries.Count; i++)
            {
                var index = i;
                var item = Instantiate(conflictTrackerItemPrefab, conflictTrackerRoot);
                item.gameObject.SetActive(true);
                item.Clicked.Subscribe(_ => _conflictTrackerClicked.OnNext(index)).AddTo(item);
                _trackerItems.Add(item);
            }

            for (var i = 0; i < entries.Count; i++)
                _trackerItems[i].Bind(entries[i]);
        }

        public void SetNpcList(ReputationFaction faction, IReadOnlyList<(Sprite icon, int rating)> entries)
        {
            var listRoot = ListRoot(faction);
            if (listRoot == null)
                return;

            FillNpcRoot(faction, listRoot, entries);
        }

        /// <summary>
        /// Updates star ratings on plaques that are already on screen.
        /// </summary>
        public void RefreshNpcRatings(ReputationFaction faction, IReadOnlyList<(Sprite icon, int rating)> entries)
        {
            if (!_spawnedSlots.TryGetValue(faction, out var spawned) || spawned.Count != entries.Count)
                return;

            for (var i = 0; i < spawned.Count; i++)
                spawned[i].Bind(entries[i].icon, entries[i].rating);
        }

        public void SetSubjectTab(CharacterKind kind)
        {
            if (!_tabsBound)
                return;

            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                var panel = Panel(faction);
                if (panel == null)
                    continue;

                panel.SetActive(SubjectMapping.ToCharacterKind(faction) == kind);
            }
        }

        private void WireExistingPanels()
        {
            if (studentsPanel == null && studentsListRoot != null)
                studentsPanel = studentsListRoot.parent.gameObject;

            if (colleaguesPanel == null && colleaguesListRoot != null)
                colleaguesPanel = colleaguesListRoot.parent.gameObject;

            if (parentsPanel == null && parentsListRoot != null)
                parentsPanel = parentsListRoot.parent.gameObject;

            if (administrationPanel == null && administrationListRoot != null)
                administrationPanel = administrationListRoot.parent.gameObject;

            if (partnersPanel == null && partnersListRoot != null)
                partnersPanel = partnersListRoot.parent.gameObject;
        }

        private void BindExistingTabs()
        {
            TryBindTab(studentsTabButton, CharacterKind.Student);
            TryBindTab(colleaguesTabButton, CharacterKind.Colleague);
            TryBindTab(parentsTabButton, CharacterKind.Parent);
            TryBindTab(administrationTabButton, CharacterKind.Administration);
            TryBindTab(partnersTabButton, CharacterKind.Partner);
        }

        private void TryBindTab(Button button, CharacterKind kind)
        {
            if (button == null)
                return;

            _tabsBound = true;
            button.OnClickAsObservable()
                .Subscribe(_ => _subjectTabClicked.OnNext(kind))
                .AddTo(this);
        }

        private void FillNpcRoot(
            ReputationFaction faction,
            Transform listRoot,
            IReadOnlyList<(Sprite icon, int rating)> entries)
        {
            ClearChildren(listRoot, npcSlotPrefab.gameObject);

            var spawned = new List<NpcSlotView>(entries.Count);
            for (var i = 0; i < entries.Count; i++)
            {
                var slot = Instantiate(npcSlotPrefab, listRoot);
                slot.gameObject.SetActive(true);
                slot.Bind(entries[i].icon, entries[i].rating);
                spawned.Add(slot);
            }

            _spawnedSlots[faction] = spawned;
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

        private Image[] Squares(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => colleaguesReputationSquares,
            ReputationFaction.Parents => parentsReputationSquares,
            ReputationFaction.Administration => administrationReputationSquares,
            ReputationFaction.Partners => partnersReputationSquares,
            _ => studentsReputationSquares
        };

        private Transform ListRoot(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => colleaguesListRoot,
            ReputationFaction.Parents => parentsListRoot,
            ReputationFaction.Administration => administrationListRoot,
            ReputationFaction.Partners => partnersListRoot,
            _ => studentsListRoot
        };

        private GameObject Panel(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => colleaguesPanel,
            ReputationFaction.Parents => parentsPanel,
            ReputationFaction.Administration => administrationPanel,
            ReputationFaction.Partners => partnersPanel,
            _ => studentsPanel
        };

        private void OnDestroy()
        {
            _speedX1.Dispose();
            _speedX2.Dispose();
            _speedX3.Dispose();
            _pause.Dispose();
            _settings.Dispose();
            _conflictTrackerClicked.Dispose();
            _subjectTabClicked.Dispose();
        }
    }

    [Serializable]
    public class WeekDayCaption
    {
        [SerializeField] private SchoolWeekDay day;
        [SerializeField] private string shortName;

        public SchoolWeekDay Day => day;
        public string ShortName => shortName;
    }
}
