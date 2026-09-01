using System;
using System.Collections.Generic;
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
        [SerializeField] private Transform targetListRoot;
        [SerializeField] private NpcSlotView npcSlotPrefab;
        [SerializeField] private Button cancelButton;

        private readonly Subject<string> _targetSelected = new();
        private readonly Subject<Unit> _cancelled = new();

        public IObservable<string> TargetSelected => _targetSelected;
        public IObservable<Unit> Cancelled => _cancelled;

        private void Awake()
        {
            cancelButton.OnClickAsObservable().Subscribe(_ => _cancelled.OnNext(Unit.Default)).AddTo(this);
            Hide();
        }

        public void Show(string title, IReadOnlyList<(string id, Sprite icon, int rating)> targets)
        {
            root.SetActive(true);
            titleText.text = title;
            ClearTargets();

            for (var i = 0; i < targets.Count; i++)
            {
                var entry = targets[i];
                var slot = Instantiate(npcSlotPrefab, targetListRoot);
                slot.gameObject.SetActive(true);
                slot.Bind(entry.icon, entry.rating, true);
                slot.Clicked.Subscribe(_ => _targetSelected.OnNext(entry.id)).AddTo(slot);
            }
        }

        public void Hide()
        {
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
