using System;
using System.Collections.Generic;
using UnityEngine;

namespace Desk.Core.School
{
    public class LocationAnchorsView : MonoBehaviour
    {
        [Serializable]
        private struct AnchorEntry
        {
            public SchoolLocationId id;
            public RectTransform anchor;
        }

        [SerializeField] private RectTransform defaultAnchor;
        [SerializeField] private List<AnchorEntry> anchors = new();

        public RectTransform GetAnchor(SchoolLocationId locationId)
        {
            for (var i = 0; i < anchors.Count; i++)
            {
                if (anchors[i].id != locationId)
                    continue;

                if (anchors[i].anchor != null)
                    return anchors[i].anchor;
            }

            return defaultAnchor;
        }
    }
}
