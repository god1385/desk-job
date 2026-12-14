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
            canvasGroup.DOFade(1f, 0.2f).SetUpdate(true);
            root.DOKill();
            root.localScale = Vector3.one * 0.92f;
            root.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        public void RefreshAt(RectTransform anchor, string title)
        {
            canvasGroup.DOKill();
            root.DOKill();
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
            root.localScale = Vector3.one;
            root.gameObject.SetActive(false);
        }

        private void ApplyContent(RectTransform anchor, string title)
        {
            titleText.text = title;
            if (anchor == null)
                return;

            root.rotation = Quaternion.identity;
            root.position = anchor.position;
            var tail = root.pivot.y <= 0.05f ? root.rect.height * 0.08f : 0f;
            root.position += new Vector3(0f, tail, 0f);
        }

        private void OnDestroy()
        {
            canvasGroup.DOKill();
            root.DOKill();
            _clicked.Dispose();
        }
    }
}
