using Desk.Core.Actions;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using Desk.Core.Evening;
using Desk.Core.GameLoop;
using Desk.Core.Hud;
using Desk.Core.School;
using Desk.Core.Stats;
using Desk.Core.Time;
using UnityEngine;
using Zenject;

namespace Desk.Installers
{
    public class GameInstaller : MonoInstaller
    {
        [SerializeField] private GameLoopConfig gameLoopConfig;
        [SerializeField] private CharacterCatalog characterCatalog;
        [SerializeField] private ConflictCatalogAsset conflictCatalogAsset;
        [SerializeField] private LocationAnchorsView locationAnchorsView;
        [SerializeField] private LocationMarkersView locationMarkersView;
        [SerializeField] private ConflictShellView conflictShellView;
        [SerializeField] private HudView hudView;
        [SerializeField] private MainMenuView mainMenuView;
        [SerializeField] private GenderSelectView genderSelectView;
        [SerializeField] private IntroAnimationView introAnimationView;
        [SerializeField] private SaturdaySummaryView saturdaySummaryView;
        [SerializeField] private DayReportView dayReportView;
        [SerializeField] private EveningView eveningView;
        [SerializeField] private EveningActionCatalog eveningActionCatalog;
        [SerializeField] private ExtraActionView extraActionView;
        [SerializeField] private GradebookSelectionView gradebookSelectionView;
        [SerializeField] private ActionBusyView actionBusyView;
        [SerializeField] private TeacherAvatarView teacherAvatarView;

        public override void InstallBindings()
        {
            Container.BindInstance(ResolveConfig());
            Container.BindInstance(characterCatalog != null
                ? characterCatalog
                : ScriptableObject.CreateInstance<CharacterCatalog>());
            Container.BindInstance(conflictCatalogAsset != null
                ? conflictCatalogAsset
                : ScriptableObject.CreateInstance<ConflictCatalogAsset>());

            Container.Bind<EveningCarryover>().AsSingle();
            Container.Bind<DayJournal>().AsSingle();
            Container.BindInterfacesAndSelfTo<GameTimeService>().AsSingle();
            Container.BindInterfacesAndSelfTo<GameStatsService>().AsSingle();
            Container.BindInterfacesAndSelfTo<WeekLoopController>().AsSingle();
            Container.BindInterfacesAndSelfTo<NpcRoster>().AsSingle();
            Container.BindInterfacesAndSelfTo<ConflictCompletionState>().AsSingle();
            Container.BindInterfacesAndSelfTo<ConflictResolver>().AsSingle();
            Container.BindInterfacesAndSelfTo<ActiveConflictService>().AsSingle();
            Container.BindInterfacesAndSelfTo<ExtraActionsController>().AsSingle();
            Container.BindInterfacesAndSelfTo<LocationMarkerController>().AsSingle();
            Container.BindInterfacesAndSelfTo<EveningController>().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<HudPresenter>().AsSingle().NonLazy();

            BindView(locationAnchorsView);
            BindView(locationMarkersView);
            Container.Bind<IConflictShellView>().FromInstance(conflictShellView);
            Container.BindInstance(conflictShellView);

            BindView(hudView);
            BindView(mainMenuView);
            BindView(genderSelectView);
            BindView(introAnimationView);
            BindView(saturdaySummaryView);
            BindView(dayReportView);
            Container.BindInstance(eveningActionCatalog);
            Container.Bind<IEveningView>().FromInstance(eveningView);
            Container.BindInstance(eveningView);
            BindView(extraActionView);
            BindView(gradebookSelectionView);
            BindView(actionBusyView);
            BindView(teacherAvatarView);
        }

        private GameLoopConfig ResolveConfig()
        {
            if (gameLoopConfig != null)
                return gameLoopConfig;

            return ScriptableObject.CreateInstance<GameLoopConfig>();
        }

        private void BindView<T>(T view) where T : Object
        {
            if (view != null)
                Container.BindInstance(view);
        }
    }
}
