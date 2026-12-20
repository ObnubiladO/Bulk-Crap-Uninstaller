using System;
using System.Runtime.CompilerServices;

namespace BrightIdeasSoftware;

public partial class ObjectListView
{
    // Resource widths are logical pixels. Remember the last deliberate width
    // and its DPI so rounding does not accumulate across fractional scales.
    private sealed class ColumnDimensions
    {
        internal readonly Dimension Width = new();
        internal readonly Dimension Min = new();
        internal readonly Dimension Max = new();
    }

    private sealed class Dimension
    {
        private int _pixels;
        private int _dpi;

        internal int Convert(int actual, int from, int to)
        {
            if (_dpi == 0 || AtDpi(_pixels, _dpi, from) != actual)
            {
                _pixels = actual;
                _dpi = from;
            }
            return AtDpi(_pixels, _dpi, to);
        }
    }

    private readonly ConditionalWeakTable<OLVColumn, ColumnDimensions> _columnSizes = new();
    private bool _initializingColumns;
    private int _columnDpi;

    private static int AtDpi(int width, int from, int to) =>
        width <= 0 || from <= 0 || to <= 0 ? width : (int)Math.Min(int.MaxValue, Math.Round(width * (double)to / from));

    private void InitializeColumnDpi()
    {
        if (_columnDpi == 0) ScaleColumnWidths(DeviceDpi);
    }

    private void ScaleColumnWidths(int dpi)
    {
        if (DesignMode || _initializingColumns || dpi <= 0 || dpi == _columnDpi) return;
        var previous = _columnDpi == 0 ? 96 : _columnDpi;
        _columnDpi = dpi;
        if (previous == dpi) return;
        foreach (var column in AllColumns)
        {
            var size = _columnSizes.GetOrCreateValue(column);
            var min = size.Min.Convert(column.MinimumWidth, previous, dpi);
            var max = size.Max.Convert(column.MaximumWidth, previous, dpi);
            var width = size.Width.Convert(column.Width, previous, dpi);
            // Remove both old limits before applying a new locked width.
            column.MinimumWidth = column.MaximumWidth = -1;
            column.MinimumWidth = min;
            column.MaximumWidth = max;
            if (!column.FillsFreeSpace) column.Width = width;
        }
        ResizeFreeSpaceFillingColumns();
    }
}
