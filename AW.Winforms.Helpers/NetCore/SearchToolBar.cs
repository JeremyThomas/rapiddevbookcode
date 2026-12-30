#if !NETFRAMEWORK
using System;
using System.Windows.Forms;
using Zuby.ADGV;

namespace ADGV
{
  /// <summary>
  ///   The search toolbar of the DG.AdvancedDataGridView package, with the names of the one in Lib\AdvancedDataGridView.dll.
  /// </summary>
  public class SearchToolBar : AdvancedDataGridViewSearchToolBar
  {
    public SearchToolBar()
    {
      Items["button_frombegin"].Name = "fromBeginButton";
      base.Search += (sender, e) => Search?.Invoke(this, new SearchToolBarSearchEventArgs(e));
    }

    public new event SearchToolBarSearchEventHandler Search;
  }

  public delegate void SearchToolBarSearchEventHandler(object sender, SearchToolBarSearchEventArgs e);

  public class SearchToolBarSearchEventArgs : EventArgs
  {
    public SearchToolBarSearchEventArgs(AdvancedDataGridViewSearchToolBarSearchEventArgs e)
    {
      ValueToSearch = e.ValueToSearch;
      ColumnToSearch = e.ColumnToSearch;
      CaseSensitive = e.CaseSensitive;
      WholeWord = e.WholeWord;
      FromBegin = e.FromBegin;
    }

    public string ValueToSearch { get; }
    public DataGridViewColumn ColumnToSearch { get; }
    public bool CaseSensitive { get; }
    public bool WholeWord { get; }
    public bool FromBegin { get; }
  }
}
#endif
