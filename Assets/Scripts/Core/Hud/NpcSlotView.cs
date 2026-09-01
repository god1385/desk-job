using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class NpcSlotView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image[] starImages = new Image[3];

        private readonly Subject<Unit> _clicked = new();

        public IObservable<Unit> Clicked => _clicked;

        private void Awake() =>
            button.OnClickAsObservable().Subscribe(_ => _clicked.OnNext(Unit.Default)).AddTo(this);

        public void Bind(Sprite icon, int rating, bool clickable = false)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
            button.interactable = clickable;

            var activeStars = Mathf.Clamp(rating, 0, starImages.Length);
            for (var i = 0; i < starImages.Length; i++)
                starImages[i].enabled = i < activeStars;
        }

        private void OnDestroy() => _clicked.Dispose();
    }
}
