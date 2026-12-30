#if !NETFRAMEWORK
using System.ComponentModel;
using System.Drawing;

namespace System.Windows.Forms
{
  /// <summary>
  ///   Shows nothing. .NET no longer has this control, and GridDataEditor hides the button that shows it.
  /// </summary>
  internal class DataGrid : Control, ISupportInitialize
  {
    public object DataSource { get; set; }
    public string DataMember { get; set; }
    public Color HeaderForeColor { get; set; }

    public void BeginInit()
    {
    }

    public void EndInit()
    {
    }
  }
}
#endif
