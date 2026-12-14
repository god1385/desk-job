using System;
using System.Collections.Generic;
using Desk.Common.Ui;
using UniRx;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Desk.Core.Hud
{
    public class DayReportView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Transform rowsRoot;
        [SerializeField] private DayReportRowView rowPrefab;
        [SerializeField] private TextMeshProUGUI totalsText;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Button continueButton;

        private readonly Subject<Unit> _continueClicked = new();
        private readonly List<DayReportRowView> _rows = new();

        public IObservable<Unit> ContinueClicked => _continueClicked;

        private void Awake()
        {
            continueButton.OnClickAsObservable().Subscribe(_ => _continueClicked.OnNext(Unit.Default)).AddTo(this);
        }

        public void Show(IReadOnlyList<(string title, string result)> rows, string totals)
        {
            root.SetActive(true);
            ClearRows();
            for (var i = 0; i < rows.Count; i++)
            {
                var row = Instantiate(rowPrefab, rowsRoot);
                row.gameObject.SetActive(true);
                row.Bind(rows[i].title, rows[i].result);
                _rows.Add(row);
            }

            totalsText.text = totals;
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)rowsRoot);
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;

            transform.SetAsLastSibling();
            WindowPresentation.PlayIn(root.transform);
        }

        public void Hide()
        {
            WindowPresentation.Reset(root.transform);
            ClearRows();
            root.SetActive(false);
        }

        private void ClearRows()
        {
            for (var i = 0; i < _rows.Count; i++)
                Destroy(_rows[i].gameObject);

            _rows.Clear();
        }

        private void OnDestroy() => _continueClicked.Dispose();
    }
}
