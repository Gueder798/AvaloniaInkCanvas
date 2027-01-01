using Avalonia;

using DotNetCampus.Numerics.Geometry;

namespace Gueder798.Inking.Shapes;

/// <summary>
/// 管理单个进行中的矩形或直线草稿。每次移动都按“起点 + 最新位置”整体替换预览。
/// </summary>
internal sealed class InkShapeDrawingSession
{
    private readonly AvaloniaSkiaInkCanvas _canvas;
    private InkShapeDraft? _draft;
    private InkShapePreview? _preview;

    public InkShapeDrawingSession(AvaloniaSkiaInkCanvas canvas)
    {
        _canvas = canvas;
    }

    public bool IsActive => _draft is not null;

    public int PointerId => _draft?.PointerId ?? -1;

    public InkShapePreview? Preview => _preview;

    public bool TryStart(int pointerId, InkShapeKind kind, Point2D anchor)
    {
        if (_draft is not null)
        {
            return false;
        }

        var settings = _canvas.Settings;
        _draft = new InkShapeDraft(
            kind,
            pointerId,
            anchor,
            anchor,
            settings.InkColor,
            InkShapeOutlineBuilder.NormalizeThickness(settings.InkThickness));
        ReplacePreview(null);
        return true;
    }

    public bool Move(int pointerId, Point2D current)
    {
        if (_draft is not { } draft || draft.PointerId != pointerId)
        {
            return false;
        }

        var updatedDraft = draft with
        {
            Current = current,
        };
        _draft = updatedDraft;
        UpdatePreview(updatedDraft);
        return true;
    }

    public bool Complete(int pointerId, Point2D current)
    {
        if (_draft is not { } draft || draft.PointerId != pointerId)
        {
            return false;
        }

        var finalDraft = draft with
        {
            Current = current,
        };

        _draft = null;
        ReplacePreview(null);

        if (InkShapeGeometry.TryCreate(finalDraft, _canvas.GetShapeCanvasBounds(), out var geometry))
        {
            var stroke = InkShapeStrokeFactory.CreateStroke(geometry, finalDraft.Color, finalDraft.Thickness);
            _canvas.CollectStaticStroke(stroke, pointerId);
        }
        else
        {
            _canvas.InvalidateVisual();
        }

        return true;
    }

    public bool Cancel(int? pointerId = null)
    {
        if (_draft is not { } draft || (pointerId is { } id && draft.PointerId != id))
        {
            return false;
        }

        _draft = null;
        ReplacePreview(null);
        _canvas.InvalidateVisual();
        return true;
    }

    private void UpdatePreview(in InkShapeDraft draft)
    {
        if (!InkShapeGeometry.TryCreate(draft, _canvas.GetShapeCanvasBounds(), out var geometry))
        {
            ReplacePreview(null);
            _canvas.InvalidateVisual();
            return;
        }

        ReplacePreview(InkShapeStrokeFactory.CreatePreview(geometry, draft.Color, draft.Thickness));
        _canvas.InvalidateVisual();
    }

    private void ReplacePreview(InkShapePreview? preview)
    {
        var oldPreview = _preview;
        _preview = preview;
        oldPreview?.Dispose();
    }
}
