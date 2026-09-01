using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class IntroAnimationView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image frameImage;
        [SerializeField] private Sprite[] frames = new Sprite[20];
        [SerializeField] private float frameDurationSeconds = 0.08f;

        private Tween _playback;

        private void Awake() => Hide();

        public void Play(Action onCompleted)
        {
            _playback?.Kill();

            root.SetActive(true);
            ApplyFrame(0);

            var lastIndex = Mathf.Max(0, frames.Length - 1);
            var duration = Mathf.Max(0.01f, frameDurationSeconds) * frames.Length;

            _playback = DOTween
                .To(() => 0f, value => ApplyFrame(Mathf.FloorToInt(value)), lastIndex + 0.999f, duration)
                .SetEase(Ease.Linear)
                .OnComplete(() =>
                {
                    Hide();
                    onCompleted();
                });
        }

        public void Hide()
        {
            _playback?.Kill();
            _playback = null;
            root.SetActive(false);
        }

        private void ApplyFrame(int index)
        {
            if (frames.Length == 0)
                return;

            var clamped = Mathf.Clamp(index, 0, frames.Length - 1);
            if (frames[clamped] != null)
                frameImage.sprite = frames[clamped];
        }

        private void OnDestroy() => _playback?.Kill();
    }
}
