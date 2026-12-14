using System;
using System.Collections;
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

        private Coroutine _playback;

        private void Awake() => Hide();

        public void Play(Action onCompleted)
        {
            if (_playback != null)
                StopCoroutine(_playback);

            root.SetActive(true);
            _playback = StartCoroutine(PlayRoutine(onCompleted));
        }

        public void Hide()
        {
            if (_playback != null)
            {
                StopCoroutine(_playback);
                _playback = null;
            }

            root.SetActive(false);
        }

        private IEnumerator PlayRoutine(Action onCompleted)
        {
            var count = Mathf.Max(1, frames.Length);
            var step = Mathf.Max(0.01f, frameDurationSeconds);
            for (var i = 0; i < count; i++)
            {
                ApplyFrame(i);
                yield return new WaitForSecondsRealtime(step);
            }

            _playback = null;
            root.SetActive(false);
            onCompleted();
        }

        private void ApplyFrame(int index)
        {
            if (frames.Length == 0)
                return;

            var clamped = Mathf.Clamp(index, 0, frames.Length - 1);
            if (frames[clamped] != null)
                frameImage.sprite = frames[clamped];
        }

        private void OnDestroy()
        {
            if (_playback != null)
                StopCoroutine(_playback);
        }
    }
}
