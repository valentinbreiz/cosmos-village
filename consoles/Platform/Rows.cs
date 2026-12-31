using System;

namespace Village;

/// <summary>A Rows of any kind, for what looks at JSON without knowing it.</summary>
public interface IRows
{
    int Count { get; }
    object? ItemAt(int index);
}

/// <summary>
/// The Array of JavaScript: read outside its length it gives nothing, written
/// past its end it grows. The browser has the real one (src/Platform).
/// </summary>
public sealed class Rows<T> : IRows
{
    private T[] _items;
    private int _count;
    /// <summary>These same rows seen as another type (Js.As), or null.</summary>
    internal object? Seen;

    public Rows() { _items = Array.Empty<T>(); }

    public Rows(int size) { _items = new T[size]; _count = size; }

    internal Rows(T[] items) { _items = items; _count = items.Length; }

    public int Count
    {
        get => _count;
        set
        {
            if (value > _items.Length)
            {
                Array.Resize(ref _items, value);
            }
            else if (value < _count)
            {
                Array.Clear(_items, value, _count - value);
            }

            _count = value;
        }
    }

    public T this[int index]
    {
        get => (uint)index < (uint)_count ? _items[index] : default!;
        set
        {
            if (index < 0)
            {
                return;
            }

            if (index >= _count)
            {
                Room(index + 1);
                _count = index + 1;
            }

            _items[index] = value;
        }
    }

    internal Span<T> Span => _items.AsSpan(0, _count);

    public object? ItemAt(int index) => this[index];

    private void Room(int size)
    {
        if (size > _items.Length)
        {
            Array.Resize(ref _items, Math.Max(size, Math.Max(4, _items.Length * 2)));
        }
    }

    public void Add(T item)
    {
        if (_count == _items.Length)
        {
            Room(_count + 1);
        }

        _items[_count++] = item;
    }

    public void AddAll(Rows<T> items)
    {
        int many = items._count;
        Room(_count + many);
        Array.Copy(items._items, 0, _items, _count, many);
        _count += many;
    }

    public T? Pop()
    {
        if (_count == 0)
        {
            return default;
        }

        T last = _items[--_count];
        _items[_count] = default!;
        return last;
    }

    public T? Last() => _count == 0 ? default : _items[_count - 1];

    public bool Has(T item) => IndexOf(item) >= 0;

    public int IndexOf(T item) => Array.IndexOf(_items, item, 0, _count);

    /// <summary>splice: takes `many` out from `from`, and gives them.</summary>
    public Rows<T> Cut(int from, int many)
    {
        from = Place(from);
        many = Math.Clamp(many, 0, _count - from);
        Rows<T> cut = Slice(from, from + many);
        Array.Copy(_items, from + many, _items, from, _count - from - many);
        Array.Clear(_items, _count - many, many);
        _count -= many;
        return cut;
    }

    private int Place(int at) => at < 0 ? Math.Max(0, _count + at) : Math.Min(at, _count);

    public Rows<T> Copy() => new Rows<T>(_items.AsSpan(0, _count).ToArray());

    public Rows<T> From(int from) => Slice(from, _count);

    public Rows<T> Slice(int from, int to)
    {
        from = Place(from);
        to = Place(to);
        return to <= from ? new Rows<T>() : new Rows<T>(_items.AsSpan(from, to - from).ToArray());
    }

    public Rows<T> Reverse()
    {
        Array.Reverse(_items, 0, _count);
        return this;
    }

    public Rows<T> Fill(T item)
    {
        Array.Fill(_items, item, 0, _count);
        return this;
    }

    public string Join(string by)
    {
        System.Text.StringBuilder text = new System.Text.StringBuilder();
        for (int i = 0; i < _count; i++)
        {
            if (i > 0)
            {
                text.Append(by);
            }

            if (_items[i] != null)
            {
                text.Append(Js.TextOf(_items[i]));
            }
        }

        return text.ToString();
    }

    [ThreadStatic] private static T[]? s_aside;

    /// <summary>In place and stable, as Array.prototype.sort. It keeps the room it needs from one time to the next.</summary>
    public Rows<T> Sort(Func<T, T, double> order)
    {
        const int Run = 12;
        T[] items = _items;
        int count = _count;
        for (int from = 0; from < count; from += Run)
        {
            int to = Math.Min(count, from + Run);
            for (int i = from + 1; i < to; i++)
            {
                T item = items[i];
                int at = i;
                while (at > from && order(items[at - 1], item) > 0)
                {
                    items[at] = items[at - 1];
                    at--;
                }

                items[at] = item;
            }
        }

        if (count <= Run)
        {
            return this;
        }

        T[] aside = s_aside == null || s_aside.Length < count ? s_aside = new T[Math.Max(count, 64)] : s_aside;
        for (int width = Run; width < count; width *= 2)
        {
            for (int from = 0; from + width < count; from += width * 2)
            {
                int middle = from + width, to = Math.Min(count, middle + width);
                // Two runs that follow one another already: nothing to do
                if (!(order(items[middle - 1], items[middle]) > 0))
                {
                    continue;
                }

                Array.Copy(items, from, aside, 0, width);
                int left = 0, right = middle, at = from;
                while (left < width && right < to)
                {
                    items[at++] = order(aside[left], items[right]) > 0 ? items[right++] : aside[left++];
                }

                Array.Copy(aside, left, items, at, width - left);
            }
        }

        Array.Clear(aside, 0, Math.Min(count, aside.Length));
        return this;
    }

    public Rows<T> Where(Func<T, bool> keep)
    {
        Rows<T> kept = new Rows<T>();
        for (int i = 0; i < _count; i++)
        {
            T item = _items[i];
            if (keep(item))
            {
                kept.Add(item);
            }
        }

        return kept;
    }

    public Rows<U> Map<U>(Func<T, U> make)
    {
        U[] made = new U[_count];
        for (int i = 0; i < made.Length; i++)
        {
            made[i] = make(this[i]);
        }

        return new Rows<U>(made);
    }

    public Rows<U> MapN<U>(Func<T, int, U> make)
    {
        U[] made = new U[_count];
        for (int i = 0; i < made.Length; i++)
        {
            made[i] = make(this[i], i);
        }

        return new Rows<U>(made);
    }

    public bool Any(Func<T, bool> test) => FindIndex(test) >= 0;

    public bool All(Func<T, bool> test)
    {
        for (int i = 0; i < _count; i++)
        {
            if (!test(_items[i]))
            {
                return false;
            }
        }

        return true;
    }

    public T? Find(Func<T, bool> test)
    {
        int at = FindIndex(test);
        return at < 0 ? default : _items[at];
    }

    public int FindIndex(Func<T, bool> test)
    {
        for (int i = 0; i < _count; i++)
        {
            if (test(_items[i]))
            {
                return i;
            }
        }

        return -1;
    }
}

public static class Rows
{
    public static Rows<T> Of<T>(params T[] items) => new Rows<T>(items);
}
