using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class TeacherAvatarView : MonoBehaviour
    {
        [SerializeField] private Image avatarImage;
        [SerializeField] private Sprite[] maleFrames = new Sprite[3];
        [SerializeField] private Sprite[] femaleFrames = new Sprite[3];

        private float _idleIntervalSeconds = 3f;
        private float _frameDurationSeconds = 0.12f;
        private bool _isMale = true;
        private bool _hasGender;
        private bool _animationEnabled;
        private bool _isPlayingAnimation;
        private float _timer;
        private int _frameIndex;

        public void Configure(float idleIntervalSeconds, float frameDurationSeconds)
        {
            _idleIntervalSeconds = Mathf.Max(0.1f, idleIntervalSeconds);
            _frameDurationSeconds = Mathf.Max(0.01f, frameDurationSeconds);
        }

        public void SetGender(bool isMale)
        {
            _isMale = isMale;
            _hasGender = true;
            _isPlayingAnimation = false;
            _frameIndex = 0;
            _timer = 0f;
            ApplyFrame(0);
        }

        public void SetAnimationEnabled(bool enabled)
        {
            _animationEnabled = enabled;
            _isPlayingAnimation = false;
            _frameIndex = 0;
            _timer = 0f;

            if (_hasGender)
                ApplyFrame(0);
        }

        private void Update()
        {
            if (!_hasGender || !_animationEnabled || avatarImage == null || !isActiveAndEnabled)
                return;

            var frames = CurrentFrames();
            if (frames == null || frames.Length == 0)
                return;

            _timer += UnityEngine.Time.deltaTime;

            if (_isPlayingAnimation)
            {
                if (_timer < _frameDurationSeconds)
                    return;

                _timer = 0f;
                _frameIndex++;

                if (_frameIndex >= frames.Length)
                {
                    _isPlayingAnimation = false;
                    _frameIndex = 0;
                    ApplyFrame(0);
                    return;
                }

                ApplyFrame(_frameIndex);
                return;
            }

            if (_timer < _idleIntervalSeconds)
                return;

            _timer = 0f;
            _isPlayingAnimation = true;
            _frameIndex = 0;
            ApplyFrame(0);
        }

        private Sprite[] CurrentFrames() => _isMale ? maleFrames : femaleFrames;

        private void ApplyFrame(int index)
        {
            var frames = CurrentFrames();
            if (frames == null || frames.Length == 0)
                return;

            var clamped = Mathf.Clamp(index, 0, frames.Length - 1);
            if (frames[clamped] != null)
                avatarImage.sprite = frames[clamped];
        }
    }
}
