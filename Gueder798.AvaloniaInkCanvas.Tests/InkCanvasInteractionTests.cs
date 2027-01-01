using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;

using Gueder798.Inking;
using Gueder798.Inking.Contexts;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Gueder798.AvaloniaInkCanvas.Tests;

[TestClass]
public class InkCanvasInteractionTests
{
    [TestMethod]
    public async Task Rectangle_DragShowsTransientPreviewAndCommitsExactlyOnceOnRelease()
    {
        // 当前 Avalonia.Headless 的会话 Dispose 会等待不退出，测试进程结束时随之释放。
        var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));

        await session.Dispatch(() =>
        {
            var inkCanvas = new InkCanvas
            {
                Width = 400,
                Height = 300,
                EditingMode = InkCanvasEditingMode.InkRectangle,
            };
            var window = new Window
            {
                Width = 400,
                Height = 300,
                Content = inkCanvas,
            };

            var collected = new List<AvaloniaSkiaInkCanvasStrokeCollectedEventArgs>();
            inkCanvas.StrokeCollected += (_, args) => collected.Add(args);

            window.Show();
            try
            {
                window.MouseDown(new Point(40, 50), MouseButton.Left);
                Assert.IsTrue(inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.IsActive);

                window.MouseMove(new Point(140, 110));
                var preview = inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview;
                Assert.IsNotNull(preview);
                Assert.AreEqual(35d, preview.Bounds.Left, 1e-4);
                Assert.AreEqual(45d, preview.Bounds.Top, 1e-4);
                Assert.AreEqual(145d, preview.Bounds.Right, 1e-4);
                Assert.AreEqual(115d, preview.Bounds.Bottom, 1e-4);

                // 回到起点时退化草稿不显示预览，再次拖开恢复，不累积此前矩形。
                window.MouseMove(new Point(40, 50));
                Assert.IsNull(inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview);
                window.MouseMove(new Point(100, 90));
                Assert.IsNotNull(inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview);
                Assert.AreEqual(105d, inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview.Bounds.Right, 1e-4);
                Assert.AreEqual(95d, inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview.Bounds.Bottom, 1e-4);

                window.MouseUp(new Point(140, 110), MouseButton.Left);

                Assert.IsFalse(inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.IsActive);
                Assert.IsNull(inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview);
                Assert.HasCount(1, inkCanvas.Strokes);
                Assert.HasCount(1, collected);
                Assert.AreSame(inkCanvas.Strokes[0], collected[0].SkiaStroke);
                Assert.AreEqual(InkStrokeGeometryKind.Rectangle, inkCanvas.Strokes[0].GeometryKind);

                // 抬起位置与最后一次移动不同，最终边界必须以抬起位置为准。
                Assert.AreEqual(145f, inkCanvas.Strokes[0].Path.Bounds.Right, 1e-4f);
                Assert.AreEqual(115f, inkCanvas.Strokes[0].Path.Bounds.Bottom, 1e-4f);
                Assert.IsFalse(inkCanvas.Strokes[0].Path.Contains(90f, 70f));
            }
            finally
            {
                window.Close();
            }
        }, CancellationToken.None);
    }

    [TestMethod]
    public async Task Rectangle_IgnoresModeSwitchDuringDragAndCancelsWhenCaptureLost()
    {
        // 当前 Avalonia.Headless 的会话 Dispose 会等待不退出，测试进程结束时随之释放。
        var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));

        await session.Dispatch(() =>
        {
            var inkCanvas = new InkCanvas
            {
                Width = 400,
                Height = 300,
                EditingMode = InkCanvasEditingMode.InkRectangle,
            };
            var window = new Window
            {
                Width = 400,
                Height = 300,
                Content = inkCanvas,
            };

            window.Show();
            try
            {
                window.MouseDown(new Point(40, 50), MouseButton.Left);
                window.MouseMove(new Point(140, 110));

                Assert.ThrowsExactly<InvalidOperationException>(() =>
                {
                    inkCanvas.EditingMode = InkCanvasEditingMode.Ink;
                });

                // 模式切换被拒绝后，本次拖动仍应正常抬起并提交矩形。
                window.MouseUp(new Point(140, 110), MouseButton.Left);
                Assert.HasCount(1, inkCanvas.Strokes);
                Assert.AreEqual(InkCanvasEditingMode.InkRectangle, inkCanvas.EditingMode);

                // 无效拖动不生成笔迹。
                window.MouseDown(new Point(20, 20), MouseButton.Left);
                window.MouseUp(new Point(21, 20), MouseButton.Left);
                Assert.HasCount(1, inkCanvas.Strokes);

                // 再次开始后让窗口关闭，验证捕获丢失后输入占用被释放，可以切换模式。
                window.MouseDown(new Point(20, 20), MouseButton.Left);
                window.MouseMove(new Point(80, 80));
                window.Close();
                Assert.IsFalse(inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.IsActive);
                inkCanvas.EditingMode = InkCanvasEditingMode.InkLine;
                Assert.AreEqual(InkCanvasEditingMode.InkLine, inkCanvas.EditingMode);
            }
            finally
            {
                if (window.IsVisible)
                {
                    window.Close();
                }
            }
        }, CancellationToken.None);
    }

    [TestMethod]
    public async Task Line_DragShowsUniformBandAndCommits()
    {
        var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));

        await session.Dispatch(() =>
        {
            var inkCanvas = new InkCanvas
            {
                Width = 400,
                Height = 300,
                EditingMode = InkCanvasEditingMode.InkLine,
            };
            var window = new Window
            {
                Width = 400,
                Height = 300,
                Content = inkCanvas,
            };

            window.Show();
            try
            {
                window.MouseDown(new Point(40, 50), MouseButton.Left);
                window.MouseMove(new Point(140, 50));

                var preview = inkCanvas.AvaloniaSkiaInkCanvas.ShapeSession.Preview;
                Assert.IsNotNull(preview);
                Assert.AreEqual(40d, preview.Bounds.Left, 1e-4);
                Assert.AreEqual(45d, preview.Bounds.Top, 1e-4);
                Assert.AreEqual(140d, preview.Bounds.Right, 1e-4);
                Assert.AreEqual(55d, preview.Bounds.Bottom, 1e-4);

                window.MouseUp(new Point(140, 50), MouseButton.Left);

                Assert.HasCount(1, inkCanvas.Strokes);
                Assert.AreEqual(InkStrokeGeometryKind.Line, inkCanvas.Strokes[0].GeometryKind);
                Assert.IsFalse(inkCanvas.Strokes[0].IsClosedGeometry);
                Assert.IsTrue(inkCanvas.Strokes[0].Path.Contains(90f, 50f));
                Assert.IsFalse(inkCanvas.Strokes[0].Path.Contains(90f, 56f));
            }
            finally
            {
                if (window.IsVisible)
                {
                    window.Close();
                }
            }
        }, CancellationToken.None);
    }

    [TestMethod]
    public async Task Rectangle_PreviewFrameAndFinalFrameArePixelIdentical()
    {
        var session = HeadlessUnitTestSession.StartNew(typeof(HeadlessTestApp));

        await session.Dispatch(() =>
        {
            var inkCanvas = new InkCanvas
            {
                Width = 400,
                Height = 300,
                EditingMode = InkCanvasEditingMode.InkRectangle,
            };
            var window = new Window
            {
                Width = 400,
                Height = 300,
                Content = inkCanvas,
            };

            window.Show();
            try
            {
                window.MouseDown(new Point(40, 50), MouseButton.Left);
                window.MouseMove(new Point(140, 110));

                var previewFrame = window.CaptureRenderedFrame();
                Assert.IsNotNull(previewFrame);
                using var previewStream = new MemoryStream();
                previewFrame.Save(previewStream);
                var previewBytes = previewStream.ToArray();

                using var previewBitmap = SkiaSharp.SKBitmap.Decode(previewBytes);
                Assert.IsNotNull(previewBitmap);
                Assert.AreEqual(SkiaSharp.SKColors.Red, previewBitmap.GetPixel(90, 50));
                Assert.AreNotEqual(SkiaSharp.SKColors.Red, previewBitmap.GetPixel(90, 80));

                window.MouseUp(new Point(140, 110), MouseButton.Left);
                Assert.HasCount(1, inkCanvas.Strokes);

                var finalFrame = window.CaptureRenderedFrame();
                Assert.IsNotNull(finalFrame);
                using var finalStream = new MemoryStream();
                finalFrame.Save(finalStream);
                var finalBytes = finalStream.ToArray();

                Assert.IsTrue(previewBytes.SequenceEqual(finalBytes),
                    "最后一帧预览与提交后的正式图形必须逐像素一致。");
            }
            finally
            {
                if (window.IsVisible)
                {
                    window.Close();
                }
            }
        }, CancellationToken.None);
    }
}
