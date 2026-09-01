using System;
using DG.Tweening;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.School
{
    public class LocationMarkerView : MonoBehaviour
    {
        [SerializeField] private RectTransform root;
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TextMeshProUGUI titleText;

        private readonly Subject<Unit> _clicked = new();

        public IObservable<Unit> Clicked => _clicked;

        private void Awake()
        {
            button.OnClickAsObservable().Subscribe(_ => _clicked.OnNext(Unit.Default)).AddTo(this);
            HideImmediate();
        }

        public void ShowAt(RectTransform anchor, string title)
        {
            ApplyContent(anchor, title);
            root.gameObject.SetActive(true);

            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, 0.2f);
            root.DOKill();
            root.localScale = Vector3.one * 0.85f;
            root.DOScale(1f, 0.25f).SetEase(Ease.OutBack);
        }

        public void RefreshAt(RectTransform anchor, string title)
        {
            ApplyContent(anchor, title);
            root.gameObject.SetActive(true);
            canvasGroup.alpha = 1f;
            root.localScale = Vector3.one;
        }

        public void HideImmediate()
        {
            canvasGroup.DOKill();
            root.DOKill();
            canvasGroup.alpha = 0f;
            root.gameObject.SetActive(false);
        }

        private void ApplyContent(RectTransform anchor, string title)
        {
            titleText.text = title;
            if (anchor == null)
                return;

            root.position = anchor.position;
            root.rotation = anchor.rotation;
        }

        private void OnDestroy() => _clicked.Dispose();
    }
}
