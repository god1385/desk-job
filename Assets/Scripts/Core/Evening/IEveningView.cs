using System;
using Desk.Core.Stats;
using UniRx;

namespace Desk.Core.Evening
{
    public interface IEveningView
    {
        IObservable<EveningActionType> ActionClicked { get; }
        IObservable<Unit> FinishedClicked { get; }
        IObservable<ReputationFaction> ProjectFactionSelected { get; }
        IObservable<Unit> SelectionDismissed { get; }

        void Show(int tokens, string finishLabel, bool isMale);
        void SetTokens(int remaining, int max);
        void SetActionEnabled(EveningActionType type, bool enabled);
        void SetStatus(string text);
        void ShowNotice(EveningNotice notice);
        void SetAwaitingChoice(bool awaiting);
        void SetDayScore(int score);
        void SetHealth(int current, int max);
        void SetReputation(ReputationFaction faction, int value, int max);
        void ShowProjectChoice();
        void HideProjectChoice();
        void Hide();
    }
}
