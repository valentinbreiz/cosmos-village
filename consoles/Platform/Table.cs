using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Village;

/// <summary>Texts as keys. That of .NET is made to resist who would choose keys that fall together, and costs five times this one.</summary>
internal static class Texts
{
    public static int Hash(string text)
    {
        ReadOnlySpan<char> letters = text;
        uint hash = (uint)letters.Length;
        int at = 0;
        for (; at + 1 < letters.Length; at += 2)
        {
            hash = (BitOperations.RotateLeft(hash, 5) + hash) ^ (letters[at] | ((uint)letters[at + 1] << 16));
        }

        if (at < letters.Length)
        {
            hash = (BitOperations.RotateLeft(hash, 5) + hash) ^ letters[at];
        }

        return (int)((hash * 0x9E3779B1) >> 1);
    }
}

/// <summary>
/// The Map of JavaScript: its keys stay in the order they came, null is a key
/// like another, and one that is not there gives nothing.
/// </summary>
public sealed class Table<K, V>
{
    private struct Entry
    {
        public int Hash, Next;
        public bool There;
        public K Key;
        public V Value;
    }

    /// <summary>As many as a power of two, of which _shift says the number: a 3DS and a Vita have no division of whole numbers.</summary>
    private int[] _first = Array.Empty<int>();
    private int _shift;
    private Entry[] _entries = Array.Empty<Entry>();
    private int _used, _count;
    /// <summary>What was asked for last, and where it is: the same picture is asked for hundreds of times in a row, by the same text.</summary>
    private object? _asked;
    private int _last;

    public Table() { }

    public Table(Table<K, V> other)
    {
        for (int i = 0; i < other._used; i++)
        {
            if (other._entries[i].There)
            {
                Set(other._entries[i].Key, other._entries[i].Value);
            }
        }
    }

    public int Count => _count;

    private static int HashOf(K key) => key == null ? 0 : (key is string text ? Texts.Hash(text) : EqualityComparer<K>.Default.GetHashCode(key)) & int.MaxValue;

    private static bool IsSame(K one, K other) =>
        one is string text ? other is string its && ((object)text == its || string.Equals(text, its)) : EqualityComparer<K>.Default.Equals(one, other);

    /// <summary>The upper bits of that product depend on all of the hash: of a double, .NET's has its lower ones empty.</summary>
    private int SlotOf(int hash) => (int)(((uint)hash * 0x9E3779B1) >> _shift);

    private int Find(K key)
    {
        if (_first.Length == 0)
        {
            return -1;
        }

        if (!typeof(K).IsValueType && _asked != null && _asked == (object?)key)
        {
            return _last;
        }

        int hash = HashOf(key);
        for (int i = _first[SlotOf(hash)] - 1; i >= 0; i = _entries[i].Next)
        {
            if (_entries[i].Hash == hash && IsSame(_entries[i].Key, key))
            {
                if (!typeof(K).IsValueType)
                {
                    _asked = key;
                    _last = i;
                }

                return i;
            }
        }

        return -1;
    }

    public V? Get(K key)
    {
        int at = Find(key);
        return at < 0 ? default : _entries[at].Value;
    }

    public bool Has(K key) => Find(key) >= 0;

    public void Set(K key, V value)
    {
        int at = Find(key);
        if (at >= 0)
        {
            _entries[at].Value = value;
            return;
        }

        if (_used == _entries.Length)
        {
            Settle(Math.Max(4, _count * 2));
        }

        int hash = HashOf(key), slot = SlotOf(hash);
        ref Entry entry = ref _entries[_used];
        entry.Hash = hash;
        entry.Key = key;
        entry.Value = value;
        entry.There = true;
        entry.Next = _first[slot] - 1;
        _first[slot] = ++_used;
        _count++;
    }

    /// <summary>Puts the entries side by side, in a table of that size.</summary>
    private void Settle(int size)
    {
        Entry[] old = _entries;
        int used = _used;
        _asked = null;
        _entries = new Entry[size];
        _first = new int[(int)BitOperations.RoundUpToPowerOf2((uint)size + 1)];
        _shift = 32 - BitOperations.Log2((uint)_first.Length);
        _used = 0;
        for (int i = 0; i < used; i++)
        {
            if (!old[i].There)
            {
                continue;
            }

            int slot = SlotOf(old[i].Hash);
            _entries[_used] = old[i];
            _entries[_used].Next = _first[slot] - 1;
            _first[slot] = ++_used;
        }
    }

    public bool Drop(K key)
    {
        if (_first.Length == 0)
        {
            return false;
        }

        int hash = HashOf(key), slot = SlotOf(hash), before = -1;
        for (int i = _first[slot] - 1; i >= 0; before = i, i = _entries[i].Next)
        {
            if (_entries[i].Hash != hash || !IsSame(_entries[i].Key, key))
            {
                continue;
            }

            if (before < 0)
            {
                _first[slot] = _entries[i].Next + 1;
            }
            else
            {
                _entries[before].Next = _entries[i].Next;
            }

            _entries[i] = default;
            _asked = null;
            if (--_count == 0)
            {
                _used = 0;
            }

            return true;
        }

        return false;
    }

    public void Clear()
    {
        Array.Clear(_first);
        Array.Clear(_entries, 0, _used);
        _asked = null;
        _used = _count = 0;
    }

    public Rows<K> Keys()
    {
        K[] keys = new K[_count];
        for (int i = 0, n = 0; i < _used; i++)
        {
            if (_entries[i].There)
            {
                keys[n++] = _entries[i].Key;
            }
        }

        return new Rows<K>(keys);
    }

    public Rows<V> Values()
    {
        V[] values = new V[_count];
        for (int i = 0, n = 0; i < _used; i++)
        {
            if (_entries[i].There)
            {
                values[n++] = _entries[i].Value;
            }
        }

        return new Rows<V>(values);
    }

    /// <summary>The value first, then its key. One may drop what is there meanwhile.</summary>
    public void Each(Action<V, K> then)
    {
        for (int i = 0; i < _used; i++)
        {
            if (_entries[i].There)
            {
                then(_entries[i].Value, _entries[i].Key);
            }
        }
    }
}

/// <summary>The Set of JavaScript.</summary>
public sealed class Group<T>
{
    private readonly Table<T, bool> _items = new Table<T, bool>();

    public Group() { }

    public Group(Rows<T> items)
    {
        for (int i = 0; items != null && i < items.Count; i++)
        {
            Add(items[i]);
        }
    }

    public int Count => _items.Count;
    public void Add(T item) => _items.Set(item, true);
    public bool Has(T item) => _items.Has(item);
    public bool Drop(T item) => _items.Drop(item);
    public void Clear() => _items.Clear();
    public Rows<T> Items() => _items.Keys();
}

/// <summary>The WeakMap of JavaScript: what was worked out of an object, for as long as the object is there.</summary>
public sealed class Notes<K, V> where K : class
{
    private readonly ConditionalWeakTable<K, StrongBox<V>> _kept = new ConditionalWeakTable<K, StrongBox<V>>();

    public V? Get(K key) => key != null && _kept.TryGetValue(key, out StrongBox<V>? there) ? there.Value : default;

    public void Set(K key, V value) => _kept.AddOrUpdate(key, new StrongBox<V>(value));

    public bool Has(K key) => key != null && _kept.TryGetValue(key, out _);
}

/// <summary>The bytes of a picture, each kept from 0 to 255: a Uint8ClampedArray.</summary>
public sealed class Bytes
{
    internal readonly byte[] Data;

    public Bytes(int size) { Data = new byte[size]; }

    public int Count => Data.Length;

    public double this[int index]
    {
        get => (uint)index < (uint)Data.Length ? Data[index] : 0;
        set
        {
            if ((uint)index < (uint)Data.Length)
            {
                Data[index] = Clamped(value);
            }
        }
    }

    public void SetPixel(double at, double r, double g, double b, double a)
    {
        int from = (int)at;
        this[from] = r;
        this[from + 1] = g;
        this[from + 2] = b;
        this[from + 3] = a;
    }

    /// <summary>As the browser: halves go to the even one, and what is no number is 0.</summary>
    internal static byte Clamped(double value) => !(value > 0) ? (byte)0 : value >= 255 ? (byte)255 : (byte)Math.Round(value, MidpointRounding.ToEven);
}
