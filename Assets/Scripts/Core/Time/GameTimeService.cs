using System;
using Desk.Core.Conflict;
using Desk.Core.GameLoop;
using UniRx;
using Zenject;

namespace Desk.Core.Time
{
    public class GameTimeService : ITickable, IDisposable
    {
        public const int DayStartSeconds = GameTimeOfDay.SchoolDayStartMinutes * 60;
        public const int DayEndSeconds = GameTimeOfDay.SchoolDayEndMinutes * 60;

        private readonly GameLoopConfig _config;
        private readonly ReactiveProperty<int> _currentTotalSeconds = new(DayStartSeconds);
        private readonly ReactiveProperty<GameSpeed> _speed = new(GameSpeed.X1);
        private readonly ReactiveProperty<bool> _systemPaused = new(false);
        private readonly ReactiveProperty<bool> _userPaused = new(false);
        private readonly ReactiveProperty<bool> _menuPaused = new(false);
        private readonly ReactiveProperty<bool> _isPaused = new(false);
        private readonly Subject<Unit> _dayEnded = new();

        public const float MaxFrameSeconds = 0.1f;

        private float _secondAccumulator;
        private bool _dayRunning;

        public GameTimeService(GameLoopConfig config)
        {
            _config = config;
        }

        public IReadOnlyReactiveProperty<int> CurrentTotalSeconds => _currentTotalSeconds;
        public IReadOnlyReactiveProperty<GameSpeed> Speed => _speed;
        public IReadOnlyReactiveProperty<bool> IsPaused => _isPaused;
        public IReadOnlyReactiveProperty<bool> UserPaused => _userPaused;
        public IReadOnlyReactiveProperty<bool> MenuPaused => _menuPaused;
        public IObservable<Unit> DayEnded => _dayEnded;

        public int CurrentTotalMinutes => _currentTotalSeconds.Value / 60;
        public GameTimeOfDay CurrentTime => GameTimeOfDay.FromTotalMinutes(CurrentTotalMinutes);

        public float RealSecondsPerGameSecond =>
            _config.BaseRealDaySeconds / (DayEndSeconds - DayStartSeconds);

        public void StartDay()
        {
            _currentTotalSeconds.Value = DayStartSeconds;
            _secondAccumulator = 0f;
            _dayRunning = true;
            _systemPaused.Value = false;
            _userPaused.Value = false;
            RefreshPaused();
        }

        /// <summary>
        /// Sets the clock speed and resumes after a player pause.
        /// </summary>
        public void SetSpeed(GameSpeed speed)
        {
            _speed.Value = speed;
            _userPaused.Value = false;
            RefreshPaused();
        }

        public void SetPaused(bool paused)
        {
            _systemPaused.Value = paused;
            RefreshPaused();
        }

        public void SetMenuPaused(bool paused)
        {
            _menuPaused.Value = paused;
            RefreshPaused();
        }

        public void ToggleUserPause()
        {
            _userPaused.Value = !_userPaused.Value;
            RefreshPaused();
        }

        /// <summary>
        /// Advances the school clock once per frame. A long hitch cannot replay the whole day.
        /// </summary>
        public void Tick()
        {
            if (!_dayRunning || _isPaused.Value)
                return;

            var delta = UnityEngine.Mathf.Min(UnityEngine.Time.deltaTime, MaxFrameSeconds);
            _secondAccumulator += delta * (int)_speed.Value;
            var step = RealSecondsPerGameSecond;
            if (step <= 0f)
                return;

            var seconds = (int)(_secondAccumulator / step);
            if (seconds <= 0)
                return;

            _secondAccumulator -= seconds * step;
            AdvanceSeconds(seconds);
        }

        /// <summary>
        /// Instantly advances the school clock by the given minutes, stopping at day end.
        /// </summary>
        public void AdvanceMinutes(int minutes)
        {
            if (minutes <= 0 || !_dayRunning)
                return;

            AdvanceSeconds(minutes * 60);
        }

        private void RefreshPaused() =>
            _isPaused.Value = _systemPaused.Value || _userPaused.Value || _menuPaused.Value;

        private void AdvanceSeconds(int seconds)
        {
            var next = _currentTotalSeconds.Value + seconds;
            if (next >= DayEndSeconds)
            {
                _currentTotalSeconds.Value = DayEndSeconds;
                _dayRunning = false;
                _dayEnded.OnNext(Unit.Default);
                return;
            }

            _currentTotalSeconds.Value = next;
        }

        public void Dispose()
        {
            _currentTotalSeconds.Dispose();
            _speed.Dispose();
            _systemPaused.Dispose();
            _userPaused.Dispose();
            _menuPaused.Dispose();
            _isPaused.Dispose();
            _dayEnded.Dispose();
        }
    }
}
