using System;
using System.Collections.Generic;
using Desk.Common.Ui;
using Desk.Core.Hud;
using TMPro;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace Desk.Core.Actions
{
    public class GradebookSelectionView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private RectTransform targetListRoot;
        [SerializeField] private NpcSlotView npcSlotPrefab;
        [SerializeField] private Button cancelButton;

        private bool _isOpen;

        private readonly Subject<string> _targetSelected = new();
        private readonly Subject<Unit> _cancelled = new();

        public IObservable<string> TargetSelected => _targetSelected;
        public IObservable<Unit> Cancelled => _cancelled;
        public bool IsOpen => _isOpen;

        private void Awake()
        {
            cancelButton.OnClickAsObservable()
                .Where(_ => _isOpen)
                .Subscribe(_ => _cancelled.OnNext(Unit.Default))
                .AddTo(this);
            Hide();
        }

        public void Show(string title, IReadOnlyList<(string id, Sprite icon, int rating)> targets)
        {
            transform.SetAsLastSibling();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            _isOpen = true;
            titleText.text = title;
            ClearTargets();
            WindowPresentation.PlayIn(root.transform);

            for (var i = 0; i < targets.Count; i++)
            {
                var entry = targets[i];
                var slot = Instantiate(npcSlotPrefab, targetListRoot);
                slot.gameObject.SetActive(true);
                slot.Bind(entry.icon, entry.rating, true);
                slot.Clicked
                    .Where(_ => _isOpen)
                    .Subscribe(_ => _targetSelected.OnNext(entry.id))
                    .AddTo(slot);
            }
        }

        public void Hide()
        {
            _isOpen = false;
            WindowPresentation.Reset(root.transform);
            ClearTargets();
            root.SetActive(false);
        }

        private void ClearTargets()
        {
            for (var i = targetListRoot.childCount - 1; i >= 0; i--)
            {
                var child = targetListRoot.GetChild(i);
                if (child.gameObject == npcSlotPrefab.gameObject)
                    continue;
                Destroy(child.gameObject);
            }
        }

        private void OnDestroy()
        {
            _targetSelected.Dispose();
            _cancelled.Dispose();
        }
    }
}
