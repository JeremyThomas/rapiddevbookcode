using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.DebuggerVisualizers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.DebugVisualizers.Tests
{
  [TestClass]
  public class DataTableTransportTest
  {
    private static DataTable Transport(DataTable source)
    {
      using (var stream = new MemoryStream())
      {
        DataTableTransport.Write(source, stream);
        return DataTableTransport.Read(stream);
      }
    }

    private static object TransportValue(object value, Type columnType = null)
    {
      // The column has the same name as the table to check that they don't clash in the XML
      var table = new DataTable("Value");
      table.Columns.Add("Value", columnType ?? value.GetType());
      table.Rows.Add(value);
      var transported = Transport(table);
      Assert.AreEqual(1, transported.Rows.Count);
      return transported.Rows[0][0];
    }

    [TestMethod]
    public void SimpleTypesKeepTheirTypeAndValue()
    {
      var values = new object[]
      {
        true, (byte) 1, (sbyte) -1, short.MinValue, ushort.MaxValue, int.MinValue, uint.MaxValue, long.MinValue, ulong.MaxValue, 1.5f, double.NaN, 1.10m,
        new DateTime(2026, 7, 1, 12, 30, 15, 123), new DateTime(2026, 7, 1, 12, 30, 15, DateTimeKind.Utc), new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.FromHours(12)),
        TimeSpan.FromMilliseconds(1234567), Guid.NewGuid()
      };
      foreach (var value in values)
        Assert.AreEqual(value, TransportValue(value), value.GetType().Name);
      CollectionAssert.AreEqual(new byte[] {0, 1, 255}, (byte[]) TransportValue(new byte[] {0, 1, 255}));
    }

    [TestMethod]
    public void StringsSurvive()
    {
      foreach (var value in new[] {"", " ", "a\r\nb\rc\nd\te", "<a>&\"'", "nul\0 and \x1b", "\uFFFF", "M\u0101ori \U0001F600"})
        Assert.AreEqual(value, TransportValue(value));
      Assert.AreEqual("bad\uFFFD", TransportValue("bad\uD800"), "Unpaired surrogates can't be encoded");
    }

    [TestMethod]
    public void NullAndEmptyStringAreDistinguished()
    {
      Assert.AreEqual(DBNull.Value, TransportValue(DBNull.Value, typeof (string)));
      Assert.AreEqual("", TransportValue("", typeof (string)));
      Assert.AreEqual(DBNull.Value, TransportValue(DBNull.Value, typeof (int)));
    }

    [TestMethod]
    public void OtherTypesBecomeStrings()
    {
      Assert.AreEqual("Friday", TransportValue(DayOfWeek.Friday));
      Assert.AreEqual("http://localhost/", TransportValue(new Uri("http://localhost/")));
      Assert.AreEqual("1", TransportValue(1, typeof (object)));
      Assert.AreEqual("\0", TransportValue('\0'));
    }

    [TestMethod]
    public void OddTablesSurvive()
    {
      var unnamed = new DataTable();
      unnamed.Columns.Add("Name with spaces & <symbols>");
      Assert.AreEqual("Name with spaces & <symbols>", Transport(unnamed).Columns[0].ColumnName);
      Assert.AreEqual(0, Transport(unnamed).Rows.Count);
      Assert.AreEqual(0, Transport(new DataTable()).Columns.Count);

      var table = new DataTable("List`1");
      table.Columns.Add("Id", typeof (int));
      table.Columns.Add("Double", typeof (int), "Id * 2");
      table.Rows.Add(1);
      table.Rows.Add(2);
      table.AcceptChanges();
      table.Rows[0].Delete();
      var transported = Transport(table);
      Assert.AreEqual("List`1", transported.TableName);
      Assert.AreEqual(1, transported.Rows.Count);
      Assert.AreEqual(4, transported.Rows[0]["Double"]);
      Assert.AreEqual(2, table.Rows.Count, "The source must not be changed");
    }

    [TestMethod]
    public void NothingToVisualize()
    {
      Assert.IsNull(DataTableTransport.Read(new MemoryStream()));
      Assert.IsNull(DataTableTransport.Read(null));
    }

    /// <summary>
    ///   Uses Visual Studio's own development host rather than our fakes, so covers its checks on the formatter policy.
    /// </summary>
    /// <remarks>The host shows the form in another AppDomain, so it can't be found with Application.OpenForms.</remarks>
    [TestCategory("Winforms"), TestMethod, Timeout(30000)]
    public void ShowInVisualizerDevelopmentHostTest()
    {
      var closer = Task.Run(() => CloseWindow("Version via a DataView", TimeSpan.FromSeconds(20)));
      new VisualizerDevelopmentHost(new List<Version> {new Version(1, 0), new Version(2, 0)}, typeof (EnumerableVisualizer), typeof (EnumerableVisualizerObjectSource)).ShowVisualizer();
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
