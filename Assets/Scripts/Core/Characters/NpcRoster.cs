using System;
using System.Collections.Generic;
using Desk.Core.Conflict;
using UniRx;
using Zenject;

namespace Desk.Core.Characters
{
    public class NpcRoster : IInitializable, IDisposable
    {
        private readonly CharacterCatalog _catalog;
        private readonly List<NpcRuntimeState> _all = new();
        private readonly ReactiveCollection<NpcRuntimeState> _students = new();
        private readonly ReactiveCollection<NpcRuntimeState> _colleagues = new();
        private readonly ReactiveCollection<NpcRuntimeState> _parents = new();
        private readonly ReactiveCollection<NpcRuntimeState> _administration = new();
        private readonly ReactiveCollection<NpcRuntimeState> _partners = new();

        public NpcRoster(CharacterCatalog catalog)
        {
            _catalog = catalog;
        }

        public IReadOnlyList<NpcRuntimeState> All => _all;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Students => _students;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Colleagues => _colleagues;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Parents => _parents;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Administration => _administration;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Partners => _partners;

        public void Initialize()
        {
            _all.Clear();
            _students.Clear();
            _colleagues.Clear();
            _parents.Clear();
            _administration.Clear();
            _partners.Clear();

            for (var i = 0; i < _catalog.Characters.Count; i++)
            {
                var definition = _catalog.Characters[i];
                var state = new NpcRuntimeState(definition);
                _all.Add(state);
                CollectionFor(definition.Kind).Add(state);
            }
        }

        public IReadOnlyReactiveCollection<NpcRuntimeState> OfKind(CharacterKind kind) =>
            CollectionFor(kind);

        public NpcRuntimeState GetById(string id)
        {
            for (var i = 0; i < _all.Count; i++)
            {
                if (_all[i].Definition.Id == id)
                    return _all[i];
            }

            return null;
        }

        /// <summary>
        /// NPCs whose kind/role match the case helper and whose rating is at least the minimum.
        /// </summary>
        public List<NpcRuntimeState> Matching(ConflictHelperRequirement requirement)
        {
            var result = new List<NpcRuntimeState>();
            for (var i = 0; i < _all.Count; i++)
            {
                if (Matches(_all[i], requirement))
                    result.Add(_all[i]);
            }

            return result;
        }

        /// <summary>
        /// True when at least one roster NPC satisfies the helper filter and minimum rating.
        /// </summary>
        public bool HasMatch(ConflictHelperRequirement requirement)
        {
            for (var i = 0; i < _all.Count; i++)
            {
                if (Matches(_all[i], requirement))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Restores every NPC rating to the asset seed for a new campaign.
        /// </summary>
        public void ResetRatings()
        {
            for (var i = 0; i < _all.Count; i++)
                _all[i].ResetRating();
        }

        private static bool Matches(NpcRuntimeState npc, ConflictHelperRequirement requirement) =>
            requirement.Matches(npc.Definition) &&
            (int)npc.Rating >= (int)requirement.MinRating;

        private ReactiveCollection<NpcRuntimeState> CollectionFor(CharacterKind kind) => kind switch
        {
            CharacterKind.Colleague => _colleagues,
            CharacterKind.Parent => _parents,
            CharacterKind.Administration => _administration,
            CharacterKind.Partner => _partners,
            _ => _students
        };

        public void Dispose()
        {
            _students.Dispose();
            _colleagues.Dispose();
            _parents.Dispose();
            _administration.Dispose();
            _partners.Dispose();
        }
    }
}
