using Gueder798.Inking.Erasing;

namespace Gueder798.Inking.Contexts;

public class ErasingCompletedEventArgs : EventArgs
{
    public ErasingCompletedEventArgs(IReadOnlyList<ErasedSkiaStroke> erasingSkiaStrokeList)
    {
        ErasingSkiaStrokeList = erasingSkiaStrokeList;
    }

    public IReadOnlyList<ErasedSkiaStroke> ErasingSkiaStrokeList { get; }
}