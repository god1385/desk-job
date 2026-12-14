using Desk.Common.Ui;
using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button playButton;
        [SerializeField] private Button exitButton;

        private readonly Subject<Unit> _playClicked = new();
        private readonly Subject<Unit> _exitClicked = new();

        public IObservable<Unit> PlayClicked => _playClicked;
        public IObservable<Unit> ExitClicked => _exitClicked;

        private void Awake()
        {
            playButton.OnClickAsObservable().Subscribe(_ => _playClicked.OnNext(Unit.Default)).AddTo(this);
            exitButton.OnClickAsObservable().Subscribe(_ => _exitClicked.OnNext(Unit.Default)).AddTo(this);
        }

        public void Show()
        {
            root.SetActive(true);
            WindowPresentation.PlayIn(root.transform);
        }

        public void Hide()
        {
            WindowPresentation.Reset(root.transform);
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            _playClicked.Dispose();
            _exitClicked.Dispose();
        }
    }
}
