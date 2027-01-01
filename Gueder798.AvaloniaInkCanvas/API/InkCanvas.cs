using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

using Gueder798.Inking.Contexts;
using Gueder798.Inking.Erasing;
using Gueder798.Inking.Interactives;
using Gueder798.Inking.Primitive;
using Gueder798.Inking.Shapes;
using Gueder798.Inking.Utils;

namespace Gueder798.Inking;

public class InkCanvas : Control
{
    public InkCanvas()
    {
        var avaloniaSkiaInkCanvas = new AvaloniaSkiaInkCanvas()
        {
            IsHitTestVisible = false
        };
        AddChild(avaloniaSkiaInkCanvas);
        AvaloniaSkiaInkCanvas = avaloniaSkiaInkCanvas;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
    }

    public InkCanvasEditingMode EditingMode
    {
        get => _editingMode;
        set
        {
            if (IsDuringInput)
            {
                throw new InvalidOperationException($"EditingMode should not be switched during the input process.");
            }

            // 正常流程下无输入时不会存在草稿；这里防御异常中断留下的预览。
            if (AvaloniaSkiaInkCanvas.ShapeSession.IsActive)
            {
                AvaloniaSkiaInkCanvas.ShapeSession.Cancel();
            }

            _editingMode = value;
            EditingModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? EditingModeChanged;

    public IReadOnlyList<SkiaStroke> Strokes => AvaloniaSkiaInkCanvas.StaticStrokeList;

    private InkCanvasEditingMode _editingMode = InkCanvasEditingMode.Ink;

    /// <summary>
    /// 为 Avalonia 实现的基于 Skia 的 InkCanvas 笔迹画布
    /// </summary>
    public AvaloniaSkiaInkCanvas AvaloniaSkiaInkCanvas { get; }

    private AvaloniaSkiaInkCanvasEraserMode EraserMode => AvaloniaSkiaInkCanvas.EraserMode;

    /// <inheritdoc cref="AvaloniaSkiaInkCanvas.StrokeCollected"/>
    public event EventHandler<AvaloniaSkiaInkCanvasStrokeCollectedEventArgs>? StrokeCollected
    {
        add => AvaloniaSkiaInkCanvas.StrokeCollected += value;
        remove => AvaloniaSkiaInkCanvas.StrokeCollected -= value;
    }

    public event EventHandler<ErasingCompletedEventArgs>? StrokeErased
    {
        add => EraserMode.ErasingCompleted += value;
        remove => EraserMode.ErasingCompleted -= value;
    }

    #region Input

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (EditingMode is InkCanvasEditingMode.None) return;

        if (IsShapeMode(EditingMode))
        {
            // 形状拖动期间只接受主指针，其他指针不能改变草稿或输入占用。
            if (AvaloniaSkiaInkCanvas.ShapeSession.IsActive)
            {
                return;
            }

            var shapeArgs = ToArgs(e);
            _inputDictionary[e.Pointer.Id] = new InputInfo(shapeArgs.StylusPoint);
            if (!AvaloniaSkiaInkCanvas.ShapeSession.TryStart(shapeArgs.Id, ToShapeKind(EditingMode), shapeArgs.StylusPoint.Point))
            {
                _inputDictionary.Remove(e.Pointer.Id);
                return;
            }

            e.Pointer.Capture(this);
            base.OnPointerPressed(e);
            return;
        }

        var args = ToArgs(e);
        _inputDictionary[e.Pointer.Id] = new InputInfo(args.StylusPoint);

        switch (EditingMode)
        {
            // 由于前面的卫语句已经提前排除了这种情况，这里的switch没有加InkCanvasEditingMode.None
            case InkCanvasEditingMode.Ink:
                if (!IsDuringInput)
                {
                    AvaloniaSkiaInkCanvas.WritingStart();
                }

                AvaloniaSkiaInkCanvas.WritingDown(in args);
                break;
            case InkCanvasEditingMode.EraseByPoint:
                EraserMode.EraserDown(in args);
                break;
            default:
                return;
        }

        base.OnPointerPressed(e);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        if (EditingMode is InkCanvasEditingMode.None) return;

        if (!_inputDictionary.TryGetValue(e.Pointer.Id, out var inputInfo))
        {
            // Mouse? Not pressed yet.
            return;
        }

        var args = ToArgs(e, inputInfo);
        inputInfo.LastStylusPoint = args.StylusPoint;

        // 同上
        switch (EditingMode)
        {
            case InkCanvasEditingMode.Ink:
                AvaloniaSkiaInkCanvas.WritingMove(in args);
                break;
            case InkCanvasEditingMode.EraseByPoint:
                EraserMode.EraserMove(in args);
                break;
            case InkCanvasEditingMode.InkRectangle:
            case InkCanvasEditingMode.InkLine:
                AvaloniaSkiaInkCanvas.ShapeSession.Move(args.Id, args.StylusPoint.Point);
                break;
            default:
                return;
        }

        base.OnPointerMoved(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (EditingMode is InkCanvasEditingMode.None) return;

        if (!_inputDictionary.Remove(e.Pointer.Id, out var inputInfo))
        {
            // Mouse? Not pressed yet.
            return;
        }

        var args = ToArgs(e);
        inputInfo.LastStylusPoint = args.StylusPoint;

        // 同上
        switch (EditingMode)
        {
            case InkCanvasEditingMode.Ink:
                AvaloniaSkiaInkCanvas.WritingUp(in args);

                if (!IsDuringInput)
                {
                    AvaloniaSkiaInkCanvas.WritingCompleted();
                }
                break;
            case InkCanvasEditingMode.EraseByPoint:
                EraserMode.EraserUp(in args);
                break;
            case InkCanvasEditingMode.InkRectangle:
            case InkCanvasEditingMode.InkLine:
                try
                {
                    if (!AvaloniaSkiaInkCanvas.ShapeSession.Complete(args.Id, args.StylusPoint.Point))
                    {
                        AvaloniaSkiaInkCanvas.ShapeSession.Cancel(args.Id);
                    }
                }
                finally
                {
                    e.Pointer.Capture(null);
                }
                break;
            default:
                return;
        }

        base.OnPointerReleased(e);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        if (IsShapeMode(EditingMode) && _inputDictionary.Remove(e.Pointer.Id, out _))
        {
            // 捕获意外丢失时不会再有 Released 事件，必须在这里结束输入占用并丢弃草稿。
            AvaloniaSkiaInkCanvas.ShapeSession.Cancel(e.Pointer.Id);
        }

        base.OnPointerCaptureLost(e);
    }

    private static bool IsShapeMode(InkCanvasEditingMode mode)
    {
        return mode is InkCanvasEditingMode.InkRectangle or InkCanvasEditingMode.InkLine;
    }

    private static InkShapeKind ToShapeKind(InkCanvasEditingMode mode)
    {
        return mode is InkCanvasEditingMode.InkRectangle ? InkShapeKind.Rectangle : InkShapeKind.Line;
    }

    class InputInfo
    {
        public InputInfo(InkStylusPoint lastStylusPoint)
        {
            LastStylusPoint = lastStylusPoint;
        }

        public InkStylusPoint LastStylusPoint { get; set; }
    }

    private readonly Dictionary<int /*Id*/, InputInfo> _inputDictionary = [];
    private bool IsDuringInput => _inputDictionary.Count != 0;

    private InkingModeInputArgs ToArgs(PointerEventArgs args, InputInfo? inputInfo = null)
    {
        PointerPoint currentPoint = args.GetCurrentPoint(AvaloniaSkiaInkCanvas);
        var inkStylusPoint = ToInkStylusPoint(currentPoint);

        IReadOnlyList<InkStylusPoint>? stylusPointList = null;
        var list = args.GetIntermediatePoints(AvaloniaSkiaInkCanvas);
        if (list.Count > 1)
        {
            stylusPointList = list.Select(ToInkStylusPoint)
                .ToList();
        }

        return new InkingModeInputArgs(args.Pointer.Id, inkStylusPoint, args.Timestamp)
        {
            StylusPointList = stylusPointList,
        };

        InkStylusPoint ToInkStylusPoint(PointerPoint point)
        {
            var pressure = EnsurePressure(currentPoint.Properties.Pressure);
            var contactRect = currentPoint.Properties.ContactRect;
            var width = contactRect.Width;
            var height = contactRect.Height;

            if (inputInfo is not null)
            {
                if (width == 0 && inputInfo.LastStylusPoint.Width is { } lastWidth)
                {
                    width = lastWidth;
                }

                if (height == 0 && inputInfo.LastStylusPoint.Height is { } lastHeight)
                {
                    height = lastHeight;
                }
            }

            var stylusPoint = new InkStylusPoint(currentPoint.Position.ToPoint2D(), pressure)
            {
                Width = width != 0 ? width : null,
                Height = height != 0 ? height : null,
            };

            return stylusPoint;
        }

        float EnsurePressure(float pressure)
        {
            // 这是一个修复补丁。在 Linux X11 上，如果前后两个点的压力是相同的，则后点将不会报告压力，此时 Avalonia 上将使用默认压力值 0.5 来填充压力值
            // 为了避免压力值抖动，将压力值修正为上一个点的压力值
            const float defaultPressure = InkStylusPoint.DefaultPressure;
            if (inputInfo != null && (pressure == 0 || Math.Abs(pressure - defaultPressure) < 0.00001))
            {
                return inputInfo.LastStylusPoint.Pressure;
            }

            return pressure;
        }
    }

    #endregion

    internal void AddChild(Control childControl)
    {
        LogicalChildren.Add(childControl);
        VisualChildren.Add(childControl);
    }

    internal void RemoveChild(Control childControl)
    {
        LogicalChildren.Remove(childControl);
        VisualChildren.Remove(childControl);
    }

    protected override Size MeasureCore(Size availableSize)
    {
        var width = availableSize.Width;
        var height = availableSize.Height;

        if (double.IsInfinity(width))
        {
            width = 0;
        }

        if (double.IsInfinity(height))
        {
            height = 0;
        }

        base.MeasureCore(availableSize);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);

        return size;
    }

    public override void Render(DrawingContext context)
    {
        // to enable hit testing
        context.DrawRectangle(Brushes.Transparent, null, new Rect(new Point(), Bounds.Size));
    }


}

