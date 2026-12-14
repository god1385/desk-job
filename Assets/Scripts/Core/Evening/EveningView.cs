using System;
using System.Collections.Generic;
using Desk.Common.Ui;
using Desk.Core.Stats;
using DG.Tweening;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Desk.Core.Evening
{
    public class EveningView : MonoBehaviour, IEveningView, IPointerClickHandler
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Sprite femaleBackground;
        [SerializeField] private Sprite maleBackground;
        [SerializeField] private EveningActionCatalog catalog;
        [SerializeField] private EveningActionButtonView actionButtonPrefab;
        [SerializeField] private Transform actionsContent;
        [SerializeField] private Image[] tokenImages = new Image[3];
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI finishLabel;
        [SerializeField] private Button finishButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private GameObject projectChoiceRoot;
        [SerializeField] private Button projectPartnersButton;
        [SerializeField] private Button projectAdministrationButton;
        [SerializeField] private SpriteLoopPlayer teacherLoop;
        [SerializeField] private Sprite[] femaleTeacherFrames;
        [SerializeField] private Sprite[] maleTeacherFrames;
        [SerializeField] private SpriteLoopPlayer catLoop;
        [SerializeField] private RectTransform phone;
        [SerializeField] private TextMeshProUGUI dismissHint;
        [SerializeField] private TextMeshProUGUI dayScoreText;
        [SerializeField] private TextMeshProUGUI healthLabel;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image[] studentsReputationSquares = new Image[5];
        [SerializeField] private Image[] colleaguesReputationSquares = new Image[5];
        [SerializeField] private Image[] parentsReputationSquares = new Image[5];
        [SerializeField] private Image[] administrationReputationSquares = new Image[5];
        [SerializeField] private Image[] partnersReputationSquares = new Image[5];
        [SerializeField] private RectTransform eveningStats;
        [SerializeField] private Image noticeImage;
        [SerializeField] private Sprite noticeDone;
        [SerializeField] private Sprite noticeTime;
        [SerializeField] private Sprite noticeSlept;

        private readonly Subject<EveningActionType> _actionClicked = new();
        private readonly Subject<Unit> _finishedClicked = new();
        private readonly Subject<ReputationFaction> _projectFactionSelected = new();
        private readonly Subject<Unit> _selectionDismissed = new();
        private readonly List<EveningActionButtonView> _buttons = new();
        private readonly Dictionary<Image, Color> _squareBaseColors = new();

        private static readonly Color NegativeSquareColor = new(0.86f, 0.28f, 0.28f, 1f);

        private const float NoticeGap = 16f;
        private const float NoticeFlySeconds = 0.35f;
        private const float NoticeHoldSeconds = 1.5f;

        private string _status = string.Empty;
        private bool _awaitingChoice;
        private Sequence _noticeTween;

        public IObservable<EveningActionType> ActionClicked => _actionClicked;
        public IObservable<Unit> FinishedClicked => _finishedClicked;
        public IObservable<ReputationFaction> ProjectFactionSelected => _projectFactionSelected;
        public IObservable<Unit> SelectionDismissed => _selectionDismissed;

        private void Awake()
        {
            SpawnActions();
            dismissHint.gameObject.SetActive(false);
            finishButton.onClick.AddListener(EmitFinished);
            if (homeButton != null)
                homeButton.onClick.AddListener(EmitFinished);
            projectPartnersButton.onClick.AddListener(() => _projectFactionSelected.OnNext(ReputationFaction.Partners));
            projectAdministrationButton.onClick.AddListener(() =>
                _projectFactionSelected.OnNext(ReputationFaction.Administration));
        }

        public void Show(int tokens, string finishLabelText, bool isMale)
        {
            root.SetActive(true);
            backgroundImage.sprite = isMale ? maleBackground : femaleBackground;
            HideProjectChoice();
            SetAwaitingChoice(false);
            SetStatus(string.Empty);
            HideNotice();
            finishLabel.text = finishLabelText;
            SetTokens(tokens, tokens);
            teacherLoop.SetFrames(isMale ? maleTeacherFrames : femaleTeacherFrames);
            teacherLoop.Play();
            catLoop.Play();
            WindowPresentation.PlayIn(root.transform);
        }

        public void SetTokens(int remaining, int max)
        {
            var shown = Mathf.Clamp(remaining, 0, tokenImages.Length);
            for (var i = 0; i < tokenImages.Length; i++)
                tokenImages[i].enabled = i < shown;
        }

        public void SetActionEnabled(EveningActionType type, bool enabled)
        {
            for (var i = 0; i < _buttons.Count; i++)
            {
                if (_buttons[i].Type == type)
                    _buttons[i].SetInteractable(enabled);
            }
        }

        public void SetStatus(string text)
        {
            _status = text;
            if (!_awaitingChoice)
                statusText.text = text;
        }

        public void ShowNotice(EveningNotice notice)
        {
            noticeImage.sprite = notice switch
            {
                EveningNotice.NotEnoughTime => noticeTime,
                EveningNotice.Slept => noticeSlept,
                _ => noticeDone
            };
            var rect = noticeImage.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            noticeImage.SetNativeSize();
            noticeImage.gameObject.SetActive(true);
            rect.SetAsLastSibling();
            _noticeTween?.Kill();

            var parent = (RectTransform)rect.parent;
            var statsBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, eveningStats);
            var width = rect.sizeDelta.x;
            var parkedX = statsBounds.max.x + NoticeGap + width * 0.5f;
            var offX = parent.rect.xMax + width;
            var y = (statsBounds.min.y + statsBounds.max.y) * 0.5f;
            rect.anchoredPosition = new Vector2(offX, y);

            _noticeTween = DOTween.Sequence()
                .Append(rect.DOAnchorPosX(parkedX, NoticeFlySeconds).SetEase(Ease.OutCubic))
                .AppendInterval(NoticeHoldSeconds)
                .Append(rect.DOAnchorPosX(offX, NoticeFlySeconds).SetEase(Ease.InCubic))
                .OnComplete(() => noticeImage.gameObject.SetActive(false))
                .SetUpdate(true);
        }

        public void SetDayScore(int score) => dayScoreText.text = $"Очки дня: {score}";

        public void SetHealth(int current, int max)
        {
            var safeMax = Mathf.Max(1, max);
            var safeCurrent = Mathf.Clamp(current, 0, safeMax);
            healthLabel.text = $"{SubjectMapping.HealthCaption} {safeCurrent}/{safeMax}";
            if (healthSlider != null)
            {
                healthSlider.minValue = 0f;
                healthSlider.maxValue = safeMax;
                healthSlider.wholeNumbers = true;
                healthSlider.interactable = false;
                healthSlider.SetValueWithoutNotify(safeCurrent);
            }

            if (healthFill != null)
                healthFill.fillAmount = safeCurrent / (float)safeMax;
        }

        public void SetReputation(ReputationFaction faction, int value, int max)
        {
            var squares = Squares(faction);
            var shown = Mathf.Clamp(Mathf.Abs(value), 0, Mathf.Min(max, squares.Length));
            for (var i = 0; i < squares.Length; i++)
            {
                var image = squares[i];
                if (!_squareBaseColors.ContainsKey(image))
                    _squareBaseColors[image] = image.color;

                image.enabled = i < shown;
                image.color = value < 0 ? NegativeSquareColor : _squareBaseColors[image];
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

        public void SetAwaitingChoice(bool awaiting)
        {
            _awaitingChoice = awaiting;
            dismissHint.gameObject.SetActive(awaiting);
            statusText.text = awaiting ? string.Empty : _status;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_awaitingChoice)
                return;

            if (RectTransformUtility.RectangleContainsScreenPoint(
                    phone,
                    eventData.position,
                    eventData.pressEventCamera))
                return;

            _selectionDismissed.OnNext(Unit.Default);
        }

        public void ShowProjectChoice() => projectChoiceRoot.SetActive(true);

        public void HideProjectChoice() => projectChoiceRoot.SetActive(false);

        public void Hide()
        {
            _awaitingChoice = false;
            dismissHint.gameObject.SetActive(false);
            teacherLoop.Stop();
            catLoop.Stop();
            WindowPresentation.Reset(root.transform);
            HideProjectChoice();
            HideNotice();
            root.SetActive(false);
        }

        private void HideNotice()
        {
            _noticeTween?.Kill();
            _noticeTween = null;
            noticeImage.gameObject.SetActive(false);
        }

        private void SpawnActions()
        {
            for (var i = actionsContent.childCount - 1; i >= 0; i--)
                Destroy(actionsContent.GetChild(i).gameObject);

            for (var i = 0; i < catalog.Actions.Count; i++)
            {
                var view = Instantiate(actionButtonPrefab, actionsContent);
                view.gameObject.SetActive(true);
                view.Bind(catalog.Actions[i], OnActionClicked, OnHovered, OnUnhovered);
                _buttons.Add(view);
            }
        }

        private void OnActionClicked(EveningActionDefinition definition) =>
            _actionClicked.OnNext(definition.Type);

        private void OnHovered(EveningActionDefinition definition)
        {
            if (_awaitingChoice)
                return;

            statusText.text = definition.FullDescription;
        }

        private void OnUnhovered()
        {
            if (_awaitingChoice)
                return;

            statusText.text = _status;
        }

        private void EmitFinished() => _finishedClicked.OnNext(Unit.Default);

        private void OnDestroy()
        {
            finishButton.onClick.RemoveListener(EmitFinished);
            if (homeButton != null)
                homeButton.onClick.RemoveListener(EmitFinished);
            _actionClicked.Dispose();
            _finishedClicked.Dispose();
            _projectFactionSelected.Dispose();
            _selectionDismissed.Dispose();
            _noticeTween?.Kill();
        }
    }
}
