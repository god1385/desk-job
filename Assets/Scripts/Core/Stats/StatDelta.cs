using System;
using UnityEngine;

namespace Desk.Core.Stats
{
    [Serializable]
    public class StatDelta
    {
        [SerializeField] private StatTarget target;
        [SerializeField] private int value;

        public StatTarget Target => target;
        public int Value => value;

        public StatDelta()
        {
        }

        public StatDelta(StatTarget target, int value)
        {
            this.target = target;
            this.value = value;
        }

        public void Set(StatTarget target, int value)
        {
            this.target = target;
            this.value = value;
        }
    }
}
