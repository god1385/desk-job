using System;
using System.Collections.Generic;
using Desk.Common.Ui;
using Desk.Core.Conflict;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Desk.Core.Hud
{
    public class ConflictShellView : MonoBehaviour, IConflictShellView
    {
        [Header("Shared")]
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Button closeButton;

        [Header("Standard panel")]
        [SerializeField] private GameObject standardRoot;
        [SerializeField] private TextMeshProUGUI standardTitleText;
        [SerializeField] private TextMeshProUGUI standardLocationText;
        [SerializeField] private TextMeshProUGUI standardDescriptionText;
        [SerializeField] private Image standardIllustrationImage;
        [SerializeField] private RectTransform choicesRoot;
        [SerializeField] private ConflictChoiceButtonView choiceButtonPrefab;

        [Header("Participant panel")]
        [SerializeField] private GameObject participantRoot;
        [SerializeField] private TextMeshProUGUI participantTitleText;
        [SerializeField] private TextMeshProUGUI participantLocationText;
        [SerializeField] private TextMeshProUGUI participantDescriptionText;
        [SerializeField] private Image participantIllustrationImage;
        [SerializeField] private Transform cardsRoot;
        [SerializeField] private ConflictParticipantCardView cardPrefab;
        [SerializeField] private Button declineButton;

        private readonly Subject<int> _choiceClicked = new();
        private readonly Subject<string> _participantSelected = new();
        private readonly Subject<Unit> _declined = new();
        private readonly Subject<Unit> _closed = new();
        private readonly List<ConflictChoiceButtonView> _spawnedChoices = new();

        public IObservable<int> ChoiceClicked => _choiceClicked;
        public IObservable<string> ParticipantSelected => _participantSelected;
        public IObservable<Unit> Declined => _declined;
        public IObservable<Unit> Closed => _closed;

        private void Awake()
        {
            closeButton.OnClickAsObservable().Subscribe(_ => _closed.OnNext(Unit.Default)).AddTo(this);
            declineButton.OnClickAsObservable().Subscribe(_ => _declined.OnNext(Unit.Default)).AddTo(this);
            Hide();
        }

        public void ShowStandard(
            string title,
            string location,
            string description,
            Sprite illustration,
            IReadOnlyList<ConflictChoiceViewData> choices)
        {
            root.SetActive(true);
            standardRoot.SetActive(true);
            participantRoot.SetActive(false);
            WindowPresentation.PlayIn(root.transform);

            standardTitleText.text = title;
            standardLocationText.text = location;
            standardDescriptionText.text = description;
            SetIllustration(standardIllustrationImage, illustration);

            transform.SetAsLastSibling();
            ClearChoices();
            for (var i = 0; i < choices.Count; i++)
            {
                var index = i;
                var choice = Instantiate(choiceButtonPrefab, choicesRoot);
                choice.gameObject.SetActive(true);
                choice.Bind(choices[i].Label, choices[i].EffectText, choices[i].IsAvailable);
                choice.SetClickHandler(() => _choiceClicked.OnNext(index));
                _spawnedChoices.Add(choice);
            }
        }

        public void ShowParticipant(
            string title,
            string location,
            string description,
            Sprite illustration,
            IReadOnlyList<ConflictParticipantCardData> cards)
        {
            root.SetActive(true);
            standardRoot.SetActive(false);
            participantRoot.SetActive(true);
            WindowPresentation.PlayIn(root.transform);

            participantTitleText.text = title;
            participantLocationText.text = location;
            participantDescriptionText.text = description;
            SetIllustration(participantIllustrationImage, illustration);

            transform.SetAsLastSibling();
            ClearCards();
            for (var i = 0; i < cards.Count; i++)
            {
                var cardData = cards[i];
                var card = Instantiate(cardPrefab, cardsRoot);
                card.gameObject.SetActive(true);
                card.Bind(cardData.DisplayName, cardData.Portrait, (int)cardData.Rating, cardData.EffectText);
                card.Clicked.Subscribe(_ => _participantSelected.OnNext(cardData.NpcId)).AddTo(card);
            }
        }

        public void SetTimer(float remainingSeconds) =>
            timerText.text = $"{Mathf.CeilToInt(remainingSeconds)}s";

        public void Hide()
        {
            WindowPresentation.Reset(root.transform);
            ClearChoices();
            ClearCards();
            standardRoot.SetActive(false);
            participantRoot.SetActive(false);
            root.SetActive(false);
        }

        private static void SetIllustration(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
        }

        private void ClearChoices()
        {
            _spawnedChoices.Clear();
            for (var i = choicesRoot.childCount - 1; i >= 0; i--)
            {
                var child = choicesRoot.GetChild(i);
                if (child.gameObject == choiceButtonPrefab.gameObject)
                    continue;
                Destroy(child.gameObject);
            }
        }

        private void ClearCards()
        {
            for (var i = cardsRoot.childCount - 1; i >= 0; i--)
            {
                var child = cardsRoot.GetChild(i);
                if (child.gameObject == cardPrefab.gameObject)
                    continue;
                Destroy(child.gameObject);
            }
        }

        private void OnDestroy()
        {
            _choiceClicked.Dispose();
            _participantSelected.Dispose();
            _declined.Dispose();
            _closed.Dispose();
        }
    }
}
