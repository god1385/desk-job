using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class ConflictChoiceButtonView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image markImage;
        [SerializeField] private Sprite markDark;
        [SerializeField] private Sprite markLight;
        [SerializeField] private Sprite markDisabled;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private TextMeshProUGUI effectText;
        [SerializeField] private LayoutElement layoutElement;

        private static readonly Color IdleColor = new(0.93f, 0.91f, 0.86f, 1f);
        private static readonly Color PressedColor = new(0.16f, 0.13f, 0.1f, 1f);
        private static readonly Color DisabledColor = new(0.45f, 0.45f, 0.48f, 1f);

        private Action _handler;
        private bool _available = true;

        private void Awake()
        {
            button.onClick.AddListener(HandleClick);
            var relay = button.GetComponent<ConflictChoicePressRelay>();
            if (relay == null)
                relay = button.gameObject.AddComponent<ConflictChoicePressRelay>();
            relay.Init(this);
        }

        public void Bind(string label, string effect, bool available = true)
        {
            labelText.text = label;
            effectText.text = effect;
            _available = available;
            button.interactable = available;
            ApplyColor(available ? IdleColor : DisabledColor);
            ApplyMark(available ? markDark : markDisabled);
        }

        public void SetClickHandler(Action handler) => _handler = handler;

        public void NotifyPointerDown()
        {
            if (!_available)
                return;

            ApplyColor(PressedColor);
            ApplyMark(markLight);
        }

        public void NotifyPointerUp()
        {
            ApplyColor(_available ? IdleColor : DisabledColor);
            ApplyMark(_available ? markDark : markDisabled);
        }

        private void ApplyColor(Color color)
        {
            labelText.color = color;
            effectText.color = color;
        }

        private void ApplyMark(Sprite sprite)
        {
            markImage.sprite = sprite;
        }

        private void HandleClick() => _handler?.Invoke();

        private void OnDestroy() => button.onClick.RemoveListener(HandleClick);
    }

    public class ConflictChoicePressRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private ConflictChoiceButtonView _view;

        public void Init(ConflictChoiceButtonView view) => _view = view;

        public void OnPointerDown(PointerEventData eventData) => _view.NotifyPointerDown();

        public void OnPointerUp(PointerEventData eventData) => _view.NotifyPointerUp();
    }
}
