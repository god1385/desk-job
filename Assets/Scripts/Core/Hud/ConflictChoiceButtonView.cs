using System;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class ConflictChoiceButtonView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private TextMeshProUGUI effectText;

        private readonly Subject<Unit> _clicked = new();

        public IObservable<Unit> Clicked => _clicked;

        private void Awake() =>
            button.OnClickAsObservable().Subscribe(_ => _clicked.OnNext(Unit.Default)).AddTo(this);

        public void Bind(string label, string effect)
        {
            labelText.text = label;
            effectText.text = effect;
        }

        private void OnDestroy() => _clicked.Dispose();
    }
}
