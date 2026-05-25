using System;
using System.Collections.Generic;

namespace GateCheck.Core
{
    public sealed class SeededRng
    {
        private uint state;

        public SeededRng(int seed)
        {
            state = seed == 0 ? 0x6D2B79F5u : unchecked((uint)seed);
        }

        public double NextDouble()
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return state / 4294967296.0;
        }

        public int Int(int minInclusive, int maxInclusive)
        {
            if (maxInclusive < minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInclusive), "Max must be greater than or equal to min.");
            }

            int span = maxInclusive - minInclusive + 1;
            return minInclusive + (int)Math.Floor(NextDouble() * span);
        }

        public T Pick<T>(IReadOnlyList<T> values)
        {
            if (values == null || values.Count == 0)
            {
                throw new ArgumentException("At least one value is required.", nameof(values));
            }

            return values[Int(0, values.Count - 1)];
        }
    }
}

