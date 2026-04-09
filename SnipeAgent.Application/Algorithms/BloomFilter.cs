using System.Text;

namespace SnipeAgent.Application.Algorithms
{
    public class BloomFilter
    {
        private readonly bool[] _bits;
        private readonly int _size;
        private readonly int _hashCount;
        private readonly object _lock = new();

        public BloomFilter(int expectedItems = 1000, double falsePositiveRate = 0.01)
        {
            _size = OptimalBitSize(expectedItems, falsePositiveRate);
            _hashCount = OptimalHashCount(_size, expectedItems);
            _bits = new bool[_size];
        }

        public void Add(string item)
        {
            lock (_lock)
            {
                foreach (var hash in GetHashes(item))
                    _bits[hash % _size] = true;
            }
        }

        public bool MightContain(string item)
        {
            lock (_lock)
            {
                return GetHashes(item).All(h => _bits[h % _size]);
            }
        }

        private IEnumerable<int> GetHashes(string item)
        {
            var bytes = Encoding.UTF8.GetBytes(item);
            for (int i = 0; i < _hashCount; i++)
            {
                int h1 = FnvHash(bytes, seed: 0);
                int h2 = FnvHash(bytes, seed: i * 2654435761);
                yield return Math.Abs(h1 + i * h2);
            }
        }

        private static int FnvHash(byte[] data, long seed)
        {
            const long fnvPrime = 16777619L;
            long hash = 2166136261L ^ seed;
            foreach (var b in data)
            {
                hash ^= b;
                hash = (hash * fnvPrime) & 0xFFFFFFFFL;
            }
            return (int)(hash & 0x7FFFFFFF);
        }

        private static int OptimalBitSize(int n, double p)
            => (int)(-n * Math.Log(p) / (Math.Log(2) * Math.Log(2)));

        private static int OptimalHashCount(int m, int n)
            => (int)(m / n * Math.Log(2));
    }
}
