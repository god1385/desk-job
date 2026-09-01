using System.Collections.Generic;
using UnityEngine;

namespace Desk.Core.Characters
{
    [CreateAssetMenu(fileName = "CharacterCatalog", menuName = "Desk Job/Character Catalog", order = 3)]
    public class CharacterCatalog : ScriptableObject
    {
        [SerializeField] private List<CharacterDefinition> characters = new();

        public IReadOnlyList<CharacterDefinition> Characters => characters;

        public List<CharacterDefinition> GetMutable() => characters;
    }
}
