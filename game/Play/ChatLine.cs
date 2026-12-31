using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// A line of the room where the game draws it: who said it, in a colour, what
/// they said after that, and the picture they sent, small, under it.
/// </summary>
public sealed class ChatLine
{
    /// <summary>Between the words and the picture.</summary>
    private const double Over = 2;
    private readonly string _head;
    private Rows<string> _rows = new Rows<string>();
    /// <summary>The room it was laid in last, or -1, and whether with its picture.</summary>
    private double _room = -1;
    private bool _isPictured;
    private Photo? _photo;

    public readonly RoomLine Said;
    /// <summary>What asks for its picture, once it was.</summary>
    public Task<Photo?>? Asked;
    /// <summary>Its picture is not to come: its words say there is one.</summary>
    public bool IsLost { get; private set; }

    public ChatLine(RoomLine said)
    {
        Said = said;
        _head = (said.Emote ? "* " : "") + said.Name;
    }

    /// <summary>All it says, for a test and for whoever hears it.</summary>
    public string Words => _head + " " + Said.Text;

    /// <summary>Its picture came, or null when it does not.</summary>
    public void Came(Photo? photo)
    {
        _photo = photo;
        IsLost = photo == null;
        _room = -1;
    }

    /// <summary>Its picture is let go of, until it is asked for again.</summary>
    public void Forget()
    {
        _photo = null;
        Asked = null;
    }

    /// <summary>Takes its size where there is that much room across: how high it is. `pictured`: with its picture, and not the words for it.</summary>
    public double Lay(Canvas pen, double room, bool pictured)
    {
        SentImage? image = Said.Picture;
        bool shows = pictured && image != null && !IsLost;
        if (room != _room || shows != _isPictured)
        {
            _room = room;
            _isPictured = shows;
            string words = shows ? Js.Sure(image).Words : Said.Text;
            _rows = Skin.Wrap(pen, words == "" ? _head : _head + " " + words, room);
        }

        return (_rows.Count * Skin.Line) + (shows ? Over + Js.Sure(image).Small.Y : 0);
    }

    /// <summary>Draws it from there, as it was laid last: the name in one colour, the rest in the other.</summary>
    public void Draw(Canvas pen, double x, double y, string name, string ink)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            string row = _rows[i];
            double top = y + (i * Skin.Line);
            if (i > 0)
            {
                Skin.Write(pen, row, x, top, ink);
            }
            else if (!Js.Starts(row, _head))
            {
                // A name longer than the line
                Skin.Write(pen, row, x, top, name);
            }
            else
            {
                Skin.Write(pen, _head, x, top, name);
                Skin.Write(pen, Js.From(row, _head.Length), x + pen.MeasureText(_head).Width, top, ink);
            }
        }

        if (!_isPictured)
        {
            return;
        }

        Spot size = Js.Sure(Said.Picture).Small;
        double under = y + (_rows.Count * Skin.Line) + Over;
        if (_photo == null)
        {
            // Its place is kept before it comes
            pen.FillStyle = Skin.Chosen;
            pen.FillRect(x, under, size.X, size.Y);
            return;
        }

        // A panel draws its pixels sharp. A photograph made small so is noise
        pen.ImageSmoothingEnabled = true;
        pen.DrawImage(_photo, 0, 0, _photo.NaturalWidth, _photo.NaturalHeight, x, under, size.X, size.Y);
        pen.ImageSmoothingEnabled = false;
    }
}
