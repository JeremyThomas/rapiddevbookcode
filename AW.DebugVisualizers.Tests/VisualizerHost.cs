using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.DebuggerVisualizers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.DebugVisualizers.Tests
{
  /// <summary>
  ///   Runs a visualizer in Visual Studio's own development host rather than our fakes, so covers its checks on the
  ///   formatter policy.
  /// </summary>
  internal static class VisualizerHost
  {
    /// <summary>
    ///   Shows the visualizer, asserts that its form appears and closes it.
    /// </summary>
    /// <remarks>The host shows the form in another AppDomain, so it can't be found with Application.OpenForms.</remarks>
    public static void AssertShows(object objectToVisualize, Type visualizer, Type visualizerObjectSource, string expectedTitle)
    {
      var closer = Task.Run(() => CloseWindow(expectedTitle, TimeSpan.FromSeconds(20)));
      new VisualizerDevelopmentHost(objectToVisualize, visualizer, visualizerObjectSource).ShowVisualizer();
      Assert.IsTrue(closer.Result, "The visualizer's form wasn't shown");
    }

    private static bool CloseWindow(string title, TimeSpan timeout)
    {
      const int wmClose = 0x10;
      for (var stopwatch = Stopwatch.StartNew(); stopwatch.Elapsed < timeout; Thread.Sleep(200))
      {
        var window = FindWindow(null, title);
        if (window != IntPtr.Zero && IsWindowVisible(window))
          return PostMessage(window, wmClose, IntPtr.Zero, IntPtr.Zero);
      }
      return false;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string windowName);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
  }
}
