using System;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class ConflictTrackerItemView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TextMeshProUGUI titleText;

        private readonly Subject<Unit> _clicked = new();

        public IObservable<Unit> Clicked => _clicked;

        private void Awake() =>
            button.OnClickAsObservable().Subscribe(_ => _clicked.OnNext(Unit.Default)).AddTo(this);

        public void Bind(string title) => titleText.text = title;

        private void OnDestroy() => _clicked.Dispose();
    }
}
