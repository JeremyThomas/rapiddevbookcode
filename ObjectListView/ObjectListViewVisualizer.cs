using System.IO;
using Microsoft.VisualStudio.DebuggerVisualizers;

namespace JesseJohnston
{
  /// <summary>
  /// The visualizer's types, for the DebuggerVisualizer attributes.
  /// </summary>
  /// <remarks>
  /// With typeof, reading the attributes of a view would load Microsoft.VisualStudio.DebuggerVisualizers.dll,
  /// which is part of Visual Studio and isn't distributed with this assembly.
  /// </remarks>
  internal static class VisualizerTypeNames
  {
    private const string AssemblyName = ", ObjectListView, Version=1.0.0.12, Culture=neutral, PublicKeyToken=30e1e0e3428e39e5";
    public const string Visualizer = "JesseJohnston.ObjectListViewVisualizer" + AssemblyName;
    public const string ObjectSource = "JesseJohnston.ObjectListViewVisualizerObjectSource" + AssemblyName;
  }

  /// <summary>
  /// A debugger visualizer for ObjectListView.
  /// </summary>
  /// <remarks>This class is used by Visual Studio, and is not intended to be called from your code.</remarks>
  public class ObjectListViewVisualizer : DialogDebuggerVisualizer
  {
    /// <summary>
    /// The data is sent as XML, so the policy isn't used to serialize, but the default, FormatterPolicy.Legacy, isn't supported
    /// since VS 2022 17.11.
    /// </summary>
    public ObjectListViewVisualizer() : base(FormatterPolicy.Json)
    {
    }

    /// <summary>
    /// Display the visualizer user interface.
    /// </summary>
    /// <remarks>This method is used by Visual Studio, and is not intended to be called from your code.</remarks>
    /// <param name="windowService">An object of type <see cref="T:Microsoft.VisualStudio.DebuggerVisualizers.IDialogVisualizerService"></see>, which provides methods your visualizer can use to display Windows forms, controls, and dialogs.</param>
    /// <param name="objectProvider">An object of type <see cref="T:Microsoft.VisualStudio.DebuggerVisualizers.IVisualizerObjectProvider"></see>. This object provides communication from the debugger side of the visualizer to the object source (<see cref="T:Microsoft.VisualStudio.DebuggerVisualizers.VisualizerObjectSource"></see>) on the debuggee side.</param>
    protected override void Show(IDialogVisualizerService windowService, IVisualizerObjectProvider objectProvider)
    {
      var snapshot = ObjectListViewSnapshot.Read(objectProvider.GetData());
      if (snapshot != null)
        using (var visualizerForm = new VisualizerForm(snapshot))
          windowService.ShowDialog(visualizerForm);
    }

    /// <summary>
    /// Tests the visualizer by hosting it outside of the debugger.
    /// </summary>
    /// <remarks>This method is not intended to be called from your code.</remarks>
    /// <param name="objectToVisualize">The object to display in the visualizer.</param>
    public static void TestShowVisualizer(object objectToVisualize)
    {
      var visualizerHost = new VisualizerDevelopmentHost(objectToVisualize, typeof (ObjectListViewVisualizer), typeof (ObjectListViewVisualizerObjectSource));
      visualizerHost.ShowVisualizer();
    }
  }

  /// <summary>
  /// Runs in the program being debugged and sends what the visualizer shows.
  /// </summary>
  /// <remarks>This class is used by Visual Studio, and is not intended to be called from your code.</remarks>
  public class ObjectListViewVisualizerObjectSource : VisualizerObjectSource
  {
    /// <summary>
    /// Writes a snapshot of the view to the stream.
    /// </summary>
    /// <param name="target">The ObjectListView being visualized.</param>
    /// <param name="outgoingData">The stream that is sent to the debugger.</param>
    public override void GetData(object target, Stream outgoingData)
    {
      var snapshot = ObjectListViewSnapshot.Create(target);
      if (snapshot != null)
        snapshot.Write(outgoingData);
    }
  }
}
