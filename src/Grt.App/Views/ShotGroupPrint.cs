// Copyright © 2026 XquiziT Arms. Licensed under the GNU General Public License v3.0; see LICENSE and NOTICE.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Grt.App.ViewModels;
using Grt.Core;

namespace Grt.App.Views;

/// <summary>A Shot group tab's picture in the report: the picture with everything the tab
/// draws on it (groups, statistics box, notes, reference). When the tab was shown in this session, the part of the
/// picture its field showed, at its zoom (so the statistics box keeps its size and place against the target); else the
/// whole picture fitted, lines and text at their on-screen size. Either way scaled into the control. The hint line and
/// the grabs are not drawn. Read-only: the calculator is only drawn.</summary>
public sealed class ShotGroupPrint : Control
{
    Bitmap? _bitmap;

    public ShotGroupPrint(ShotGroupViewModel calc) => Calc = calc;

    /// <summary>The calculator drawn: the tab's own, so the print shows the tab as it is (its units, the selected group).</summary>
    public ShotGroupViewModel Calc { get; }

    /// <summary>The tab's field view drawn, or null for the whole picture.</summary>
    ShotGroupFieldView? View => Calc.FieldView is { } v && v.Fits(Calc.Sheet.Picture) ? v : null;

    /// <summary>The size the print is laid out from: the field's when its view is drawn, else the picture's.</summary>
    internal static Size Native(ShotGroupViewModel calc, ShotGroupPicture pic) =>
        calc.FieldView is { } v && v.Fits(pic) ? new Size(v.Width, v.Height) : new Size(pic.Width, pic.Height);

    /// <summary>Control pixels per field pixel (the view drawn) or per picture pixel (the whole picture).</summary>
    double Scale(ShotGroupPicture p) => Bounds.Width > 0 && Bounds.Height > 0 && Native(Calc, p) is var n
        ? Math.Min(Bounds.Width / n.Width, Bounds.Height / n.Height) : 0;

    /// <summary>Control pixels per picture pixel at the control's size (tests).</summary>
    internal double Zoom => Calc.Sheet.Picture is { Width: >= 1, Height: >= 1 } p ? Scale(p) * (View?.Zoom ?? 1) : 0;

    public override void Render(DrawingContext ctx)
    {
        if (Calc.Sheet.Picture is not { Width: >= 1, Height: >= 1 } pic || Scale(pic) is not (> 0 and var scale)) return;
        // decoded once per control; not disposed by hand: the printed pages record what it drew (as the gallery's
        // pictures, it goes with the control)
        _bitmap ??= ShotGroupView.Decode(pic);
        if (View is { } v)
        {
            using (ctx.PushClip(new Rect(0, 0, v.Width * scale, v.Height * scale)))
            using (ctx.PushTransform(Matrix.CreateScale(v.Zoom, v.Zoom) * Matrix.CreateTranslation(v.X, v.Y) * Matrix.CreateScale(scale, scale)))
                ShotGroupView.Draw(ctx, Calc, _bitmap, 1 / v.Zoom);
            return;
        }
        using (ctx.PushTransform(Matrix.CreateScale(scale, scale)))
            ShotGroupView.Draw(ctx, Calc, _bitmap, 1 / scale);
    }
}
