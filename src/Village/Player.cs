namespace Village;

/// <summary>
/// Who walks: the rules of the web village (stride.js, bases.js). One goes by
/// quarters of a tile in eight ways, which is what the live server accepts.
/// </summary>
internal sealed class Player(World world)
{
    private const float Quarter = 0.25f;
    private const float WalkMs = 75;
    private const float Sprint = 1.75f;

    private float _fromX, _fromY, _toX = world.SpawnX, _toY = world.SpawnY;
    private float _progress, _stepMs = 1;
    private bool _moving;

    /// <summary>Where the player is drawn, in tiles.</summary>
    public float X { get; private set; } = world.SpawnX;
    public float Y { get; private set; } = world.SpawnY;

    /// <summary>Puts the player somewhere else at once.</summary>
    public void Put(float x, float y)
    {
        _moving = false;
        X = _toX = MathF.Round(x * 4) / 4;
        Y = _toY = MathF.Round(y * 4) / 4;
    }

    /// <summary>Walks for so many milliseconds in the way held: -1, 0 or 1 on each side.</summary>
    public void Update(float ms, int across, int down, bool sprints)
    {
        if (!_moving && !Start(across, down, sprints))
        {
            return;
        }

        _progress += ms;
        while (_progress >= _stepMs)
        {
            float left = _progress - _stepMs;
            _moving = false;
            X = _toX;
            Y = _toY;
            if (!Start(across, down, sprints))
            {
                return;
            }

            _progress = left;
        }

        float along = _progress / _stepMs;
        X = _fromX + ((_toX - _fromX) * along);
        Y = _fromY + ((_toY - _fromY) * along);
    }

    private bool Start(int across, int down, bool sprints)
    {
        if (across == 0 && down == 0)
        {
            return false;
        }

        float x = _toX, y = _toY;
        // A slant needs both its sides free, or one would go through a corner
        bool beside = across != 0 && IsWalkable(x + (across * Quarter), y);
        bool above = down != 0 && IsWalkable(x, y + (down * Quarter));
        bool slant = beside && above && IsWalkable(x + (across * Quarter), y + (down * Quarter));
        if (!beside && !above)
        {
            return false;
        }

        _fromX = x;
        _fromY = y;
        _toX = beside ? x + (across * Quarter) : x;
        _toY = slant || !beside ? y + (down * Quarter) : y;
        _stepMs = WalkMs * (slant ? MathF.Sqrt(2) : 1) / (sprints ? Sprint : 1);
        _progress = 0;
        _moving = true;
        return true;
    }

    private bool IsWalkable(float x, float y)
    {
        // The feet: half a tile, a quarter from the place's corner
        int left = (int)(x * 4) + 1, top = (int)(y * 4) + 1;
        return !world.IsBlocked(left, top) && !world.IsBlocked(left + 1, top) && !world.IsBlocked(left, top + 1) && !world.IsBlocked(left + 1, top + 1);
    }
}
