using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Desk.Core.Evening
{
    public class EveningActionButtonView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image plaqueImage;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI effectText;

        private EveningActionDefinition _definition;
        private Action<EveningActionDefinition> _clicked;
        private Action<EveningActionDefinition> _hovered;
        private Action _unhovered;

        public EveningActionType Type => _definition.Type;

        public void Bind(
            EveningActionDefinition definition,
            Action<EveningActionDefinition> clicked,
            Action<EveningActionDefinition> hovered,
            Action unhovered)
        {
            _definition = definition;
            _clicked = clicked;
            _hovered = hovered;
            _unhovered = unhovered;
            titleText.text = definition.Title;
            effectText.text = definition.ShortEffect;
            if (definition.Plaque != null)
                plaqueImage.sprite = definition.Plaque;
            var baked = definition.Plaque != null && definition.Plaque.name.StartsWith("rest_action_");
            titleText.gameObject.SetActive(!baked);
        }

        public void SetInteractable(bool value) => button.interactable = value;

        public void OnPointerEnter(PointerEventData eventData) => _hovered?.Invoke(_definition);

        public void OnPointerExit(PointerEventData eventData) => _unhovered?.Invoke();

        private void Awake() => button.onClick.AddListener(HandleClick);

        private void HandleClick() => _clicked?.Invoke(_definition);

        private void OnDestroy() => button.onClick.RemoveListener(HandleClick);
    }
}
