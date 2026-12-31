# Gueder798.InkCanvas

The InkCanvas control for .NET applications, such as Avalonia, providing a versatile canvas for handwriting and drawing.

书写笔迹画板

| Build | NuGet |
|--|--|
|![](https://github.com/Gueder798/AvaloniaInkCanvas/workflows/.NET%20Build/badge.svg)|[![](https://img.shields.io/nuget/v/Gueder798.AvaloniaInkCanvas.svg)](https://www.nuget.org/packages/Gueder798.AvaloniaInkCanvas)|

[中文文档](./README_zh-CN.md)

This project originated from: https://github.com/AvaloniaUI/Avalonia/issues/1477

![](./docs/images/Image1.png)

## Avalonia InkCanvas

### Quick Start

1. Install the NuGet package [`Gueder798.AvaloniaInkCanvas`](https://www.nuget.org/packages/Gueder798.AvaloniaInkCanvas)

   ```xml
     <ItemGroup>
       <PackageReference Include="Gueder798.AvaloniaInkCanvas" Version="1.0.0" />
     </ItemGroup>
   ```

2. Use the `InkCanvas` control in XAML:

   ```xml
   xmlns:inking="using:Gueder798.Inking"
   
   <inking:InkCanvas x:Name="InkCanvas"/>
   ```

3. Switch input modes in code:

    ```csharp
          // Switch to ink mode
          InkCanvas.EditingMode = InkCanvasEditingMode.Ink;
          // Switch to eraser mode
          InkCanvas.EditingMode = InkCanvasEditingMode.EraseByPoint;
    ```

### FAQ

**Q:** Does this library support AOT (Ahead-Of-Time) compilation?

**A:** Yes, this library supports AOT compilation. It has been tested and confirmed to work correctly in AOT environments.

**Q:** Can this library be used in Linux environments?

**A:** Yes, this library can be used in Linux environments. It is built on Avalonia and SkiaSharp, which are cross-platform frameworks that support Linux.

**Q:** Can I directly use this library to create a high-performance handwriting whiteboard application?

**A:** No, due to the rendering performance limitations of Avalonia, this library cannot currently be used to create high-performance handwriting whiteboard applications. If you need a high-performance handwriting whiteboard application, it is recommended to add a WPF acceleration layer on the Windows platform to use WPF for rendering strokes to improve performance; on the Linux platform, use native X11 rendering to enhance performance. For related discussions, please refer to <https://github.com/AvaloniaUI/Avalonia/discussions/18702>

### Advanced Usage

#### Switch stroke renderer

The library includes the following stroke renderers by default:

- `SimpleInkRender`: A simple and fast stroke renderer suitable for most scenarios. It uses a straightforward algorithm and performs well, but in some input cases strokes may showaliasing.
- `WpfForSkiaInkStrokeRenderer`: A renderer that uses WPF's stroke rendering algorithm adapted for Skia. It provides higher-quality strokes at the cost of performance. Its implementation is based on the WPF open-source codebase and is more complex.

Example of switching the stroke renderer:

```csharp
AvaloniaSkiaInkCanvasSettings settings = InkCanvas.SkiaInkCanvas.Settings;

// Use the WPF-based stroke renderer
settings.InkStrokeRenderer = new WpfForSkiaInkStrokeRenderer();

// Revert to the default (simple) stroke renderer
settings.InkStrokeRenderer = null;
```

Note: Using `WpfForSkiaInkStrokeRenderer` only utilizes the stroke rendering algorithm from the WPF open-source repository and does not depend on the WPF framework itself.

#### Handle stroke collected event

```csharp
        InkCanvas.StrokeCollected += (o, args) =>
        {
            var addedStroke = args.SkiaStroke; // Use addedStroke as needed
        };
```


#### Handle stroke erased event

```csharp
        InkCanvas.StrokeErased += (o, args) =>
        {
            foreach (ErasedSkiaStroke erasedSkiaStroke in args.ErasingSkiaStrokeList)
            {
                if (erasedSkiaStroke.IsErased)
                {
                    // The stroke was erased; it may be split into multiple new strokes,
                    // or it may be fully erased resulting in 0 new strokes. 
                    IReadOnlyList<SkiaStroke> newStrokes = erasedSkiaStroke.NewStrokeList;

                    foreach (var skiaStroke in newStrokes)
                    {
                        // Process each resulting stroke segment
                    }
                }
                else
                {
                    // The stroke was not erased; it remains unchanged
                    SkiaStroke originalStroke = erasedSkiaStroke.OriginStroke;
                }
            }
        };
```


#### Control eraser properties

Control eraser behavior via `AvaloniaSkiaInkCanvasSettings`, for example:

```csharp
        AvaloniaSkiaInkCanvasSettings settings = InkCanvas.SkiaInkCanvas.Settings;
        settings.EraserSize = new Size(100, 200);
```

#### How to customize the eraser view

1. Create a custom eraser control by inheriting from `Control` and implementing the `IEraserView` interface.
2. Assign a delegate that creates an instance of your custom eraser control to the `EraserViewCreator` property of `InkCanvas.AvaloniaSkiaInkCanvas.Settings`.

Example code:

```csharp
internal class CustomEraserView : Control, IEraserView
{
    ...
}

        var settings = InkCanvas.AvaloniaSkiaInkCanvas.Settings;
        settings.EraserViewCreator = new DelegateEraserViewCreator(() => new CustomEraserView());
```

Note: You cannot dynamically change the `EraserViewCreator` property during usage; it should only be set during initialization. Ensure to set this property before any eraser views are created.

#### Save strokes as SVG image

You can export the strokes drawn on the `InkCanvas` to an SVG image format. Here's an example of how to do this:

```csharp
    private void SaveStrokeAsSvgButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var saveFolder = Path.Join(AppContext.BaseDirectory, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}");
        Directory.CreateDirectory(saveFolder);

        using var skPaint = new SKPaint();
        skPaint.IsAntialias = true;
        skPaint.Style = SKPaintStyle.Fill;

        for (var i = 0; i < InkCanvas.Strokes.Count; i++)
        {
            var saveSvgFile = Path.Join(saveFolder, $"{i}.svg");
            using var fileStream = File.Create(saveSvgFile);

            var stroke = InkCanvas.Strokes[i];

            var bounds = InkCanvas.Bounds.ToSKRect();
            using var skCanvas = SKSvgCanvas.Create(bounds, fileStream);

            skPaint.Color = stroke.Color;
            skCanvas.DrawPath(stroke.Path, skPaint);
        }
    }
```

# Contributing

[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg?style=flat-square)](https://github.com/Gueder798/AvaloniaInkCanvas/pulls)

If you would like to contribute, feel free to create a [Pull Request](https://github.com/Gueder798/AvaloniaInkCanvas/pulls), or give us [Bug Report](https://github.com/Gueder798/AvaloniaInkCanvas/issues/new).

# License

[![](https://img.shields.io/badge/License-LGPL--3.0-blue?style=flat-square)](./LICENSE)

This project is licensed under the [GNU Lesser General Public License v3.0](./LICENSE) (`LGPL-3.0-only`). The text of the GNU GPL v3.0, which LGPL-3.0 incorporates by reference, is in [COPYING](./COPYING).

This repository is a fork of the MIT-licensed [DotNetCampus.InkCanvas](https://github.com/dotnet-campus/DotNetCampus.InkCanvas). Portions originating from the original project and other third parties remain under their original MIT licenses; see [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md) for the retained notices. Releases published before the license change (including tag `1.0.0`) remain available under the MIT License.