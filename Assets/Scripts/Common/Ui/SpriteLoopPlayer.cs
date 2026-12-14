using UnityEngine;
using UnityEngine.UI;

namespace Desk.Common.Ui
{
    public class SpriteLoopPlayer : MonoBehaviour
    {
        [SerializeField] private Image target;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float frameDurationSeconds = 0.12f;
        [SerializeField] private float minIdleSeconds = 0.5f;
        [SerializeField] private float maxIdleSeconds = 2.8f;

        private float _timer;
        private float _idleRemaining;
        private float _currentFrameDuration;
        private int _index;
        private bool _playing;

        public void Configure(Image image, Sprite[] loopFrames, float durationSeconds)
        {
            target = image;
            frames = loopFrames;
            frameDurationSeconds = Mathf.Max(0.01f, durationSeconds);
            ResetPlayback(false);
            ApplyFrame();
        }

        public void SetFrames(Sprite[] loopFrames)
        {
            frames = loopFrames;
            ResetPlayback(false);
            ApplyFrame();
        }

        public void Play()
        {
            _playing = true;
            ResetPlayback(true);
            ApplyFrame();
        }

        public void Stop()
        {
            _playing = false;
            ResetPlayback(false);
            ApplyFrame();
        }

        private void Update()
        {
            if (!_playing || frames == null || frames.Length == 0 || target == null)
                return;

            var dt = Time.unscaledDeltaTime;
            if (_idleRemaining > 0f)
            {
                _idleRemaining -= dt;
                return;
            }

            _timer += dt;
            if (_timer < _currentFrameDuration)
                return;

            _timer = 0f;
            _index++;
            if (_index >= frames.Length)
            {
                _index = 0;
                _idleRemaining = RandomIdle();
                RollFrameDuration();
                ApplyFrame();
                return;
            }

            RollFrameDuration();
            ApplyFrame();
        }

        private void ResetPlayback(bool randomize)
        {
            _timer = 0f;
            _index = randomize && frames != null && frames.Length > 0
                ? Random.Range(0, frames.Length)
                : 0;
            _idleRemaining = randomize ? Random.Range(0f, maxIdleSeconds) : 0f;
            RollFrameDuration();
        }

        private float RandomIdle() =>
            Random.Range(Mathf.Min(minIdleSeconds, maxIdleSeconds), Mathf.Max(minIdleSeconds, maxIdleSeconds));

        private void RollFrameDuration() =>
            _currentFrameDuration = Random.Range(
                Mathf.Max(0.04f, frameDurationSeconds * 0.65f),
                frameDurationSeconds * 1.45f);

        private void ApplyFrame()
        {
            if (target == null || frames == null || frames.Length == 0)
                return;

            var frame = frames[Mathf.Clamp(_index, 0, frames.Length - 1)];
            if (frame != null)
                target.sprite = frame;
        }
    }
}
