using System;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class ConflictParticipantCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image portraitImage;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI effectText;
        [SerializeField] private Image[] starImages = new Image[3];

        private readonly Subject<Unit> _clicked = new();

        public IObservable<Unit> Clicked => _clicked;

        private void Awake() =>
            button.OnClickAsObservable().Subscribe(_ => _clicked.OnNext(Unit.Default)).AddTo(this);

        public void Bind(string displayName, Sprite portrait, int rating, string effect)
        {
            nameText.text = displayName;
            if (effectText != null)
                effectText.text = effect;
            portraitImage.sprite = portrait;
            portraitImage.enabled = portrait != null;

            var activeStars = Mathf.Clamp(rating, 0, starImages.Length);
            for (var i = 0; i < starImages.Length; i++)
                starImages[i].enabled = i < activeStars;
        }

        private void OnDestroy() => _clicked.Dispose();
    }
}
