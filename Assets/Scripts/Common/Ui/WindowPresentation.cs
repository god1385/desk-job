using DG.Tweening;
using UnityEngine;

namespace Desk.Common.Ui
{
    public static class WindowPresentation
    {
        private const float FadeFrom = 0.85f;

        public static void PlayIn(Transform root)
        {
            root.DOKill();
            root.localScale = Vector3.one;

            if (IsFullBleed(root))
            {
                var group = root.GetComponent<CanvasGroup>();
                if (group == null)
                    return;

                group.DOKill();
                group.blocksRaycasts = true;
                group.interactable = true;
                group.alpha = FadeFrom;
                group.DOFade(1f, 0.18f).SetUpdate(true);
                return;
            }

            root.localScale = new Vector3(0.96f, 0.96f, 1f);
            root.DOScale(Vector3.one, 0.22f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        public static void Reset(Transform root)
        {
            root.DOKill();
            root.localScale = Vector3.one;
            var group = root.GetComponent<CanvasGroup>();
            if (group == null)
                return;

            group.DOKill();
            group.blocksRaycasts = true;
            group.interactable = true;
            group.alpha = 1f;
        }

        private static bool IsFullBleed(Transform root)
        {
            if (root is not RectTransform rect)
                return false;

            return rect.anchorMin.x <= 0.01f &&
                   rect.anchorMin.y <= 0.01f &&
                   rect.anchorMax.x >= 0.99f &&
                   rect.anchorMax.y >= 0.99f &&
                   rect.sizeDelta.sqrMagnitude < 4f;
        }

    }
}
