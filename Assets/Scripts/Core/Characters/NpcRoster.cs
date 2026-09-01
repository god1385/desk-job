using System;
using System.Collections.Generic;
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

        public NpcRoster(CharacterCatalog catalog)
        {
            _catalog = catalog;
        }

        public IReadOnlyList<NpcRuntimeState> All => _all;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Students => _students;
        public IReadOnlyReactiveCollection<NpcRuntimeState> Colleagues => _colleagues;

        public void Initialize()
        {
            _all.Clear();
            _students.Clear();
            _colleagues.Clear();

            for (var i = 0; i < _catalog.Characters.Count; i++)
            {
                var definition = _catalog.Characters[i];
                if (definition == null)
                    continue;

                var state = new NpcRuntimeState(definition);
                _all.Add(state);

                if (definition.Kind == CharacterKind.Student)
                    _students.Add(state);
                else
                    _colleagues.Add(state);
            }
        }

        public NpcRuntimeState GetById(string id)
        {
            for (var i = 0; i < _all.Count; i++)
            {
                if (_all[i].Definition.Id == id)
                    return _all[i];
            }

            return null;
        }

        public void Dispose()
        {
            _students.Dispose();
            _colleagues.Dispose();
        }
    }
}
