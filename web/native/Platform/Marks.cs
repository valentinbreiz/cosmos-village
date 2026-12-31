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
    private const int PageBits = 9, Words = 1 << (PageBits - 5);
    private const double Largest = 9007199254740992, High = 67108864;

    private readonly Dictionary<long, int> _pages = new Dictionary<long, int>();
    private uint[] _bits = Array.Empty<uint>();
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

    /// <summary>In two halves of 26 bits: a 3DS has an instruction from a double to an int, none to a long.</summary>
    private static bool IsWhole(double item, out long page, out int at)
    {
        if (!(item >= 0 && item < Largest))
        {
            (page, at) = (-1, 0);
            return false;
        }

        int high = (int)(item * (1 / High));
        double rest = item - (high * High);
        int low = (int)rest;
        page = ((long)high << (26 - PageBits)) | (uint)(low >> PageBits);
        at = low & ((1 << PageBits) - 1);
        return low == rest;
    }

    public void Add(double item)
    {
        if (!IsWhole(item, out long page, out int bit))
        {
            (_others ??= new Table<double, bool>()).Set(item, true);
            return;
        }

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

        _bits[at + (bit >> 5)] |= 1u << (bit & 31);
    }

    public bool Has(double item)
    {
        if (!IsWhole(item, out long page, out int bit))
        {
            return _others != null && _others.Has(item);
        }

        int at = Find(page);
        return at >= 0 && (_bits[at + (bit >> 5)] >> (bit & 31) & 1) != 0;
    }

    public bool Drop(double item)
    {
        if (!Has(item))
        {
            return false;
        }

        if (!IsWhole(item, out long page, out int bit))
        {
            return _others!.Drop(item);
        }

        _bits[Find(page) + (bit >> 5)] &= ~(1u << (bit & 31));
        return true;
    }
}
