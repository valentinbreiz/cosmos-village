using System;
using System.Collections.Generic;

namespace Village;

/// <summary>
/// A Set of whole numbers in long runs: the two hundred thousand quarters of a tile
/// nobody walks on take a bit each rather than forty bytes. What is no such number
/// is kept as it is, beside.
/// </summary>
public sealed class Marks
{
    private const int PageBits = 9, Words = 1 << (PageBits - 6);
    private const double Largest = 9007199254740992;

    private readonly Dictionary<long, int> _pages = new Dictionary<long, int>();
    private ulong[] _bits = Array.Empty<ulong>();
    private int _count;
    private Table<double, bool>? _others;
    /// <summary>The page asked for last: the next one is mostly on it too.</summary>
    private long _last = -1;
    private int _lastAt;

    private int Find(long page)
    {
        if (page == _last)
        {
            return _lastAt;
        }

        if (!_pages.TryGetValue(page, out int at))
        {
            return -1;
        }

        (_last, _lastAt) = (page, at);
        return at;
    }

    private static bool IsWhole(double item, out long whole)
    {
        whole = item >= 0 && item < Largest ? (long)item : -1;
        return whole == item;
    }

    public void Add(double item)
    {
        if (!IsWhole(item, out long whole))
        {
            (_others ??= new Table<double, bool>()).Set(item, true);
            return;
        }

        long page = whole >> PageBits;
        int at = Find(page);
        if (at < 0)
        {
            at = _count++ * Words;
            if (at == _bits.Length)
            {
                Array.Resize(ref _bits, Math.Max(16 * Words, at * 2));
            }

            _pages.Add(page, at);
            (_last, _lastAt) = (page, at);
        }

        _bits[at + ((int)(whole >> 6) & (Words - 1))] |= 1UL << (int)(whole & 63);
    }

    public bool Has(double item)
    {
        if (!IsWhole(item, out long whole))
        {
            return _others != null && _others.Has(item);
        }

        int at = Find(whole >> PageBits);
        return at >= 0 && (_bits[at + ((int)(whole >> 6) & (Words - 1))] >> (int)(whole & 63) & 1) != 0;
    }

    public bool Drop(double item)
    {
        if (!Has(item))
        {
            return false;
        }

        if (!IsWhole(item, out long whole))
        {
            return _others!.Drop(item);
        }

        _bits[Find(whole >> PageBits) + ((int)(whole >> 6) & (Words - 1))] &= ~(1UL << (int)(whole & 63));
        return true;
    }
}
