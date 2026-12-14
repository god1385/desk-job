using Desk.Common.Ui;
using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Hud
{
    public class GenderSelectView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button maleButton;
        [SerializeField] private Button femaleButton;

        private readonly Subject<Unit> _maleSelected = new();
        private readonly Subject<Unit> _femaleSelected = new();

        public IObservable<Unit> MaleSelected => _maleSelected;
        public IObservable<Unit> FemaleSelected => _femaleSelected;

        private void Awake()
        {
            maleButton.OnClickAsObservable().Subscribe(_ => _maleSelected.OnNext(Unit.Default)).AddTo(this);
            femaleButton.OnClickAsObservable().Subscribe(_ => _femaleSelected.OnNext(Unit.Default)).AddTo(this);
            Hide();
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
            _maleSelected.Dispose();
            _femaleSelected.Dispose();
        }
    }
}
