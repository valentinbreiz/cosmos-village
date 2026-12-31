using System;

namespace Village;

/// <summary>Plays a tape through the canvas anybody has: nothing here knows who draws.</summary>
internal static class Player
{
    /// <summary>`isFirst`: with the canvases as they were when the tape began.</summary>
    public static void Play(Tape tape, bool isFirst, Action frame)
    {
        Tape.Deed[] deeds = tape.Deeds;
        for (int i = 0; i < deeds.Length; i++)
        {
            ref Tape.Deed deed = ref deeds[i];
            if (deed.Canvas < 0)
            {
                frame();
                continue;
            }

            Surface surface = tape.Surfaces[deed.Canvas];
            if (ReferenceEquals(deed.What, "canvas"))
            {
                if (isFirst)
                {
                    Begin(surface, (Tape.Start)deed.With!);
                }

                continue;
            }

            if (ReferenceEquals(deed.What, "=width"))
            {
                surface.Width = deed.Numbers[0];
            }
            else if (ReferenceEquals(deed.What, "=height"))
            {
                surface.Height = deed.Numbers[0];
            }
            else if (deed.What[0] == '=')
            {
                Set(surface.Pen(), ref deed);
            }
            else
            {
                Do(surface.Pen(), ref deed);
            }
        }
    }

    private static void Begin(Surface surface, Tape.Start start)
    {
        surface.Width = start.Width;
        surface.Height = start.Height;
        if (start.Pixels != null)
        {
            Pixels pixels = new Pixels(start.Width, start.Height);
            start.Pixels.CopyTo(pixels.Data.Data, 0);
            surface.Pen().PutImageData(pixels, 0, 0);
        }
    }

    private static void Set(Canvas pen, ref Tape.Deed deed)
    {
        switch (deed.What)
        {
            case "=fillStyle": pen.FillStyle = deed.Text; break;
            case "=strokeStyle": pen.StrokeStyle = deed.Text; break;
            case "=lineWidth": pen.LineWidth = deed.Numbers[0]; break;
            case "=lineJoin": pen.LineJoin = deed.Text; break;
            case "=lineCap": pen.LineCap = deed.Text; break;
            case "=globalAlpha": pen.GlobalAlpha = deed.Numbers[0]; break;
            case "=globalCompositeOperation": pen.GlobalCompositeOperation = deed.Text; break;
            case "=imageSmoothingEnabled": pen.ImageSmoothingEnabled = deed.Numbers[0] != 0; break;
            case "=imageSmoothingQuality": pen.ImageSmoothingQuality = deed.Text; break;
            case "=font": pen.Font = deed.Text; break;
            case "=textAlign": pen.TextAlign = deed.Text; break;
            case "=textBaseline": pen.TextBaseline = deed.Text; break;
            default: throw new InvalidOperationException("not known: " + deed.What);
        }
    }

    private static void Do(Canvas pen, ref Tape.Deed deed)
    {
        double[] n = deed.Numbers;
        switch (deed.What)
        {
            case "save": pen.Save(); break;
            case "restore": pen.Restore(); break;
            case "translate": pen.Translate(n[0], n[1]); break;
            case "rotate": pen.Rotate(n[0]); break;
            case "scale": pen.Scale(n[0], n[1]); break;
            case "setTransform": pen.SetTransform(n[0], n[1], n[2], n[3], n[4], n[5]); break;
            case "setLineDash": pen.SetLineDash((Rows<double>)deed.With!); break;
            case "clearRect": pen.ClearRect(n[0], n[1], n[2], n[3]); break;
            case "fillRect": pen.FillRect(n[0], n[1], n[2], n[3]); break;
            case "strokeRect": pen.StrokeRect(n[0], n[1], n[2], n[3]); break;
            case "beginPath": pen.BeginPath(); break;
            case "closePath": pen.ClosePath(); break;
            case "moveTo": pen.MoveTo(n[0], n[1]); break;
            case "lineTo": pen.LineTo(n[0], n[1]); break;
            case "arc" when n.Length > 5: pen.ArcBack(n[0], n[1], n[2], n[3], n[4], n[5] != 0); break;
            case "arc": pen.Arc(n[0], n[1], n[2], n[3], n[4]); break;
            case "arcTo": pen.ArcTo(n[0], n[1], n[2], n[3], n[4]); break;
            case "ellipse": pen.Ellipse(n[0], n[1], n[2], n[3], n[4], n[5], n[6]); break;
            case "rect": pen.Rect(n[0], n[1], n[2], n[3]); break;
            case "roundRect": pen.RoundRect(n[0], n[1], n[2], n[3], n[4]); break;
            case "quadraticCurveTo": pen.QuadraticCurveTo(n[0], n[1], n[2], n[3]); break;
            case "fill" when deed.Text != "": pen.FillBy(deed.Text); break;
            case "fill": pen.Fill(); break;
            case "stroke": pen.Stroke(); break;
            case "clip" when deed.Text != "": pen.ClipBy(deed.Text); break;
            case "clip": pen.Clip(); break;
            case "fillText": pen.FillText(deed.Text, n[0], n[1]); break;
            case "strokeText": pen.StrokeText(deed.Text, n[0], n[1]); break;
            case "measureText": pen.MeasureText(deed.Text); break;
            case "drawImage" when n.Length == 2: pen.DrawAt((Picture)deed.With!, n[0], n[1]); break;
            case "drawImage" when n.Length == 4: pen.DrawTo((Picture)deed.With!, n[0], n[1], n[2], n[3]); break;
            case "drawImage": pen.DrawImage((Picture)deed.With!, n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7]); break;
            case "putImageData": pen.PutImageData((Pixels)deed.With!, n[0], n[1]); break;
            case "getImageData": pen.GetImageData(n[0], n[1], n[2], n[3]); break;
            default: throw new InvalidOperationException("not known: " + deed.What);
        }
    }
}
