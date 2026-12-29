using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using AW.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Tests
{
  [TestClass, TestCategory("No database")]
  public class DataHelperTest
  {
    /// <summary>
    ///   Compares with LocalDB's command line tool.
    /// </summary>
    [TestMethod]
    public void GetSqlLocalDBInstanceNamesGivesAllInstances()
    {
      var expected = GetInstanceNamesFromTool().Select(name => DataHelper.LocalDBInstancePrefix + name).ToList();
      CollectionAssert.AreEquivalent(expected, DataHelper.GetSqlLocalDBInstanceNames().ToList());
    }

    private static string[] GetInstanceNamesFromTool()
    {
      var startInfo = new ProcessStartInfo("SqlLocalDB.exe", "info") {UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true};
      try
      {
        using (var process = Process.Start(startInfo))
        {
          var output = process.StandardOutput.ReadToEnd();
          process.WaitForExit();
          Assert.AreEqual(0, process.ExitCode, output);
          return output.Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()).Where(line => line != "").ToArray();
        }
      }
      catch (Win32Exception)
      {
        Assert.Inconclusive("SqlLocalDB.exe was not found, so LocalDB is probably not installed");
        throw;
      }
    }
  }
}
