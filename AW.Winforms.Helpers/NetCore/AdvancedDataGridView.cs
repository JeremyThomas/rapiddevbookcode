#if !NETFRAMEWORK
using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace ADGV
{
  /// <summary>
  ///   What the grid's code uses of Lib\AdvancedDataGridView.dll, on top of the DG.AdvancedDataGridView package. .NET 9 and later can't read
  ///   the images in that DLL.
  /// </summary>
  public class AdvancedDataGridView : Zuby.ADGV.AdvancedDataGridView
  {
    public AdvancedDataGridView()
    {
      // The package would also change the BindingSource itself, but the grid's code does that, and not always
      base.SortStringChanged += (sender, e) =>
      {
        e.Cancel = true;
        SortStringChanged?.Invoke(this, e);
      };
      base.FilterStringChanged += (sender, e) =>
      {
        e.Cancel = true;
        FilterStringChanged?.Invoke(this, e);
      };
      SortStringChangedInvokeBeforeDatasourceUpdate = true;
      FilterStringChangedInvokeBeforeDatasourceUpdate = true;
    }

    public new event EventHandler SortStringChanged;

    public new event EventHandler FilterStringChanged;

    /// <summary>
    ///   For new columns. Only says whether they have a filter, as the package always sorts.
    /// </summary>
    [DefaultValue(ADGVColumnHeaderCellBehavior.SortingFiltering)]
    public ADGVColumnHeaderCellBehavior DefaultCellBehavior { get; set; } = ADGVColumnHeaderCellBehavior.SortingFiltering;

    /// <summary>
    ///   For new columns. The package groups by day or by the full time.
    /// </summary>
    [DefaultValue(ADGVFilterMenuDateTimeGrouping.Second)]
    public ADGVFilterMenuDateTimeGrouping DefaultDateTimeGrouping { get; set; } = ADGVFilterMenuDateTimeGrouping.Second;

    public void ClearSort(bool fireEvent = false)
    {
      CleanSort(fireEvent);
    }

    public void ClearFilter(bool fireEvent = false)
    {
      CleanFilter(fireEvent);
    }

    protected override void OnColumnAdded(DataGridViewColumnEventArgs e)
    {
      base.OnColumnAdded(e);
      // A handler of the event can have replaced the column
      if (!Columns.Contains(e.Column))
        return;
      SetFilterDateAndTimeEnabled(e.Column, DefaultDateTimeGrouping > ADGVFilterMenuDateTimeGrouping.Day);
      if (DefaultCellBehavior != ADGVColumnHeaderCellBehavior.SortingFiltering)
        SetFilterEnabled(e.Column, false);
    }
  }

  public enum ADGVColumnHeaderCellBehavior : byte
  {
    DisabledHidden,
    Disabled,
    SortingStandartGlyph,
    Sorting,
    SortingFiltering
  }

  public enum ADGVFilterMenuDateTimeGrouping : byte
  {
    None,
    Year,
    Month,
    Day,
    Hour,
    Minute,
    Second
  }
}
#endif
