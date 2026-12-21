using System.Collections.Generic;

namespace UnityEditorPlus.Editor
{
    /// <summary>按进入顺序淘汰旧行。滚动浏览大型工程时，缓存大小与资源总数无关。</summary>
    internal sealed class RowCache<TKey, TValue>
    {
        private readonly Dictionary<TKey, TValue> _values = new();
        private readonly Queue<TKey> _order = new();
        private readonly int _capacity;

        internal RowCache(int capacity = 4096)
        {
            if (capacity < 1) throw new System.ArgumentOutOfRangeException(nameof(capacity));
            _capacity = capacity;
        }

        internal int Count => _values.Count;

        internal bool TryGetValue(TKey key, out TValue value) => _values.TryGetValue(key, out value);

        internal void Store(TKey key, TValue value)
        {
            if (_values.TryAdd(key, value))
            {
                if (_order.Count == _capacity) _values.Remove(_order.Dequeue());
                _order.Enqueue(key);
            }
            else
            {
                _values[key] = value;
            }
        }

        internal void Clear()
        {
            _values.Clear();
            _order.Clear();
        }
    }
}
