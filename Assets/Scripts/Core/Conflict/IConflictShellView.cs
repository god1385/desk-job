using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

namespace Desk.Core.Conflict
{
    public interface IConflictShellView
    {
        IObservable<int> ChoiceClicked { get; }
        IObservable<string> ParticipantSelected { get; }
        IObservable<Unit> Declined { get; }
        IObservable<Unit> Closed { get; }

        void ShowStandard(
            string title,
            string location,
            string description,
            Sprite illustration,
            IReadOnlyList<ConflictChoiceViewData> choices);

        void ShowParticipant(
            string title,
            string location,
            string description,
            Sprite illustration,
            IReadOnlyList<ConflictParticipantCardData> cards);

        void SetTimer(float remainingSeconds);
        void Hide();
    }
}
