using System;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What Handling offers, on the page: a small box where one clicked, and the bar of what is in hand.</summary>
public sealed class PieceBox : IPieceView
{
    /// <summary>Between the box and the piece.</summary>
    private const double Gap = 8;
    /// <summary>How far above the click the box may go to clear the piece, in tiles: a tree is higher than that.</summary>
    private const double Clear = 2.2;

    /// <summary>The canvas of the village, which gets the keys back.</summary>
    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Dom.HTMLElement _box = Elements.ById<Dom.HTMLElement>("village-object"), _name = Elements.ById<Dom.HTMLElement>("village-object-name"),
        _note = Elements.ById<Dom.HTMLElement>("village-object-note"), _bar = Elements.ById<Dom.HTMLElement>("village-hand"),
        _barNote = Elements.ById<Dom.HTMLElement>("village-hand-note"), _cancel = Elements.ById<Dom.HTMLElement>("village-hand-cancel");
    private readonly Dom.HTMLButtonElement _use = Elements.ById<Dom.HTMLButtonElement>("village-object-use"), _move = Elements.ById<Dom.HTMLButtonElement>("village-object-move"),
        _remove = Elements.ById<Dom.HTMLButtonElement>("village-object-delete");

    public PieceBox(Dom.HTMLCanvasElement canvas) { _canvas = canvas; }

    public void Serve(Handling handling)
    {
        Events.Listen(_use, "click", _ => handling.Use());
        Events.Listen(_move, "click", _ => handling.Lift());
        Events.Listen(_remove, "click", _ => handling.Remove());
        Events.Listen(_cancel, "click", _ => handling.Drop());
        Events.ListenAll("keydown", e => Pressed(handling, Js.As<Dom.KeyboardEvent>(e)));
        Events.Listen(_canvas, "pointerdown", _ => handling.StopWalking());
        Events.ListenAll("resize", _ => handling.Close());
    }

    private void Pressed(Handling handling, Dom.KeyboardEvent e)
    {
        if (Elements.IsIn(e.target, "form, dialog, input, select"))
        {
            return;
        }

        // A key is the player's own way: they no longer go where they clicked
        handling.StopWalking();
        if (e.key != "Escape" || !handling.IsBusy)
        {
            return;
        }

        handling.Drop();
        handling.Close();
        Elements.Focus(_canvas);
    }

    public void Open(PieceOffer offer, MapClick at)
    {
        _name.textContent = offer.Kind.Name;
        Draw(offer);
        _box.hidden = false;
        Place(offer, at);
    }

    public void Draw(PieceOffer offer)
    {
        _use.hidden = offer.Use == null;
        if (offer.Use != null)
        {
            _use.textContent = offer.Use;
        }

        _use.disabled = offer.IsAsking || !offer.CanUse;
        _move.hidden = _remove.hidden = !offer.IsMovable;
        _move.disabled = _remove.disabled = offer.IsAsking || offer.IsKept;
        _note.hidden = offer.Note == "";
        if (offer.Note != "")
        {
            _note.textContent = offer.Note;
        }
    }

    public void Close() => _box.hidden = true;

    public void DrawBar(Notice notice, bool carrying)
    {
        _bar.hidden = !notice.IsShown;
        _cancel.hidden = !carrying;
        if (notice.IsShown)
        {
            _barNote.textContent = notice.Words;
            Elements.Toggle(_barNote, "data-wrong", notice.IsWrong);
        }
    }

    /// <summary>Above the piece as it is drawn, or under it where there is no room.</summary>
    private void Place(PieceOffer offer, MapClick at)
    {
        Piece piece = offer.Piece;
        double ground = piece.Y + piece.Height, middle = at.Left + ((piece.X + (piece.Width / 2) - at.X) * at.Size);
        double foot = at.Top + (Math.Max(ground - offer.Kind.Height - at.Y, -Clear) * at.Size) - Gap;
        FloatingBox.Place(_box, _canvas, middle, foot, at.Top + ((ground - at.Y) * at.Size) + Gap);
    }
}
