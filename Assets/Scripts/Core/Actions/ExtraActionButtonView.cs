using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Actions
{
    public class ExtraActionButtonView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image fillImage;

        private readonly Subject<Unit> _clicked = new();

        public IObservable<Unit> Clicked => _clicked;

        private void Awake()
        {
            button.OnClickAsObservable().Subscribe(_ => _clicked.OnNext(Unit.Default)).AddTo(this);
            SetReady();
        }

        public void SetLocked()
        {
            button.interactable = false;
            ApplyVisual(fillImage.fillAmount, 0.5f);
        }

        public void SetReady()
        {
            button.interactable = true;
            ApplyVisual(1f, 1f);
        }

        public void SetCastProgress(float normalized)
        {
            button.interactable = true;
            var t = Mathf.Clamp01(normalized);
            ApplyVisual(t, 0.5f + 0.5f * t);
        }

        public void SetCooldownProgress(float normalized)
        {
            button.interactable = false;
            var t = Mathf.Clamp01(normalized);
            ApplyVisual(t, 0.5f + 0.5f * t);
        }

        private void ApplyVisual(float fillAmount, float alpha)
        {
            if (fillImage != iconImage)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Radial360;
                fillImage.fillOrigin = (int)Image.Origin360.Top;
                fillImage.fillClockwise = true;
                fillImage.fillAmount = fillAmount;
            }

            var color = iconImage.color;
            color.a = alpha;
            iconImage.color = color;
        }

        private void OnDestroy() => _clicked.Dispose();
    }
}
