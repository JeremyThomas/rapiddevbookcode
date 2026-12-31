using System;
using System.Collections;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Windows.Forms;
using AW.Helper;
using AW.Winforms.Helpers;
using AW.Winforms.Helpers.DataEditor;
using AW.Winforms.Helpers.Forms;
using AW.Winforms.Helpers.Misc;
using JesseJohnston;
using Microsoft.VisualStudio.DebuggerVisualizers;

//http://msdn.microsoft.com/en-us/library/aa991998(VS.100).aspx 'Use IVisualizerObjectProvider..::.GetData when the object is not serializable by .NET and requires custom serialization. 
// In that case, you must also override the VisualizerObjectSource..::.Serialize method.'

namespace AW.DebugVisualizers
{
  public class EnumerableVisualizer : DialogDebuggerVisualizer
  {
    private IDialogVisualizerService _modalService;

    public const string VisualizerWebSite = "https://github.com/JeremyThomas/rapiddevbookcode/wiki/EnumerableDebugVisualizer";

    /// <summary>
    ///   The data is sent by <see cref="DataTableTransport" />, so the policy isn't used to serialize, but the default,
    ///   FormatterPolicy.Legacy, isn't supported since VS 2022 17.11.
    /// </summary>
    public EnumerableVisualizer() : base(FormatterPolicy.Json)
    {
    }

    /// <summary>
    ///   Shows the user interface for the visualizer
    /// </summary>
    /// <param name="windowService">
    ///   An object of type
    ///   <see cref="T:Microsoft.VisualStudio.DebuggerVisualizers.IDialogVisualizerService" />, which provides methods your
    ///   visualizer can use to display Windows forms, controls, and dialogs.
    /// </param>
    /// <param name="objectProvider">
    ///   An object of type
    ///   <see cref="T:Microsoft.VisualStudio.DebuggerVisualizers.IVisualizerObjectProvider" />. This object provides
    ///   communication from the debugger side of the visualizer to the object source (
    ///   <see cref="T:Microsoft.VisualStudio.DebuggerVisualizers.VisualizerObjectSource" />) on the debuggee side.
    /// </param>
    protected override void Show(IDialogVisualizerService windowService, IVisualizerObjectProvider objectProvider)
    {
      _modalService = windowService;
      if (_modalService == null)
        throw new NotSupportedException("This debugger does not support modal visualizers");

      var dataTable = DataTableTransport.Read(objectProvider.GetData());
      if (dataTable != null)
        _modalService.ShowDialog(CreateDataViewForm(dataTable.DefaultView));
    }

    public static Form CreateDataViewForm(IEnumerable enumerable)
    {
      var toolStripButtonAbout = new ToolStripButton
      {
        DisplayStyle = ToolStripItemDisplayStyle.Text,
        ImageTransparentColor = Color.Magenta,
        Name = "toolStripButtonAbout",
        Size = new Size(44, 25),
        Text = "About",
        ToolTipText = "About"
      };
      toolStripButtonAbout.Click += (sender, e) => {AboutBox.ShowAboutBoxWithVersion(Application.OpenForms[0], FileVersionInfo.GetVersionInfo(Application.ExecutablePath).ProductVersion, VisualizerWebSite);};
      return FrmDataEditor.CreateDataViewForm(enumerable, toolStripButtonAbout);
    }
  }

  public class EnumerableVisualizerObjectSource : VisualizerObjectSource
  {
    static EnumerableVisualizerObjectSource()
    {
      AddConvertersAndDescriptors.AddIfNotAllready();
    }

    #region Overrides of VisualizerObjectSource

    /// <summary>
    ///   Gets data from the specified object and serializes it into the outgoing data stream
    ///   This class implements the debugee side of the visualizer. It is responsible for running the commands against the
    ///   server.
    /// </summary>
    /// <remarks>
    ///   The enumerable is copied to a DataTable, which is sent as XML. So the visualizer shows a snapshot of the items'
    ///   properties, and those that aren't simple types are shown as strings.
    /// </remarks>
    /// <param name="target">Object being visualized.</param>
    /// <param name="outgoingData">Outgoing data stream.</param>
    /// <see cref="http://msdn.microsoft.com/en-us/library/bb669096.aspx" />
    public override void GetData(object target, Stream outgoingData)
    {
      var wr = target as WeakReference;
      if (wr != null)
        target = wr.Target;
      var enumerable = target as IEnumerable;
      if (enumerable != null)
      {
        var queryable = enumerable as IQueryable;
        if (queryable != null)
          enumerable = queryable.Take(100);
        // AllFields because DataTableTransport converts what can't be sent, and unlike the other modes keeps nulls as nulls
        DataTableTransport.Write(enumerable.CopyToDataTable(ObjectShredder.ShreddingMode.AllFields), outgoingData, MetaDataHelper.ConvertToIdentifiableString);
      }
      else
      {
        var table = target as DataTable;
        if (table != null)
          DataTableTransport.Write(table, outgoingData, MetaDataHelper.ConvertToIdentifiableString);
      }
    }

    #endregion
  }
}