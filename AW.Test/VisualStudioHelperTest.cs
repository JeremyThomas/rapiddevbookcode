using System;
using System.IO;
using AW.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Tests
{
  [TestClass, TestCategory("No database")]
  public class VisualStudioHelperTest
  {
    [TestMethod]
    public void GetVisualStudioVersionFromMajorVersion()
    {
      Assert.AreEqual(VisualStudioVersion.VS2017, VisualStudioHelper.GetVisualStudioVersion(15));
      Assert.AreEqual(VisualStudioVersion.VS2019, VisualStudioHelper.GetVisualStudioVersion(16));
      Assert.AreEqual(VisualStudioVersion.VS2022, VisualStudioHelper.GetVisualStudioVersion(17));
      Assert.AreEqual(VisualStudioVersion.VS2026, VisualStudioHelper.GetVisualStudioVersion(18));
      Assert.AreEqual(VisualStudioVersion.Other, VisualStudioHelper.GetVisualStudioVersion(99));
    }

    [TestMethod]
    public void UserDirNameUsesTheYearUntil2026()
    {
      Assert.AreEqual("Visual Studio 2017", VisualStudioHelper.GetVisualStudioUserDirName(VisualStudioVersion.VS2017));
      Assert.AreEqual("Visual Studio 2022", VisualStudioHelper.GetVisualStudioUserDirName(VisualStudioVersion.VS2022));
      Assert.AreEqual("Visual Studio 18", VisualStudioHelper.GetVisualStudioUserDirName(VisualStudioVersion.VS2026));
    }

    [TestMethod]
    public void VS2022DirsBelongToVS2022()
    {
      AssertDirsBelongToVersion(VisualStudioVersion.VS2022, @"\2022\");
    }

    [TestMethod]
    public void VS2026DirsBelongToVS2026()
    {
      AssertDirsBelongToVersion(VisualStudioVersion.VS2026, @"\18\");
    }

    [TestMethod]
    public void CopyDebuggerVisualizerCopiesBothSides()
    {
      var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
      try
      {
        var visualizer = Path.Combine(root, "Visualizer.exe");
        var suppliedByVisualStudio = Path.Combine(root, "Microsoft.VisualStudio.DebuggerVisualizers.dll");
        var visualizersDir = Path.Combine(root, "Visualizers");
        File.WriteAllText(visualizer, "1");
        File.WriteAllText(suppliedByVisualStudio, "");
        try
        {
          VisualStudioHelper.CopyDebuggerVisualizer(new[] {visualizer}, visualizersDir);
          Assert.Fail("Expected DirectoryNotFoundException");
        }
        catch (DirectoryNotFoundException)
        {
        }

        Directory.CreateDirectory(visualizersDir);
        foreach (var contents in new[] {"1", "2"}) // The second time it has to overwrite
        {
          File.WriteAllText(visualizer, contents);
          File.SetLastWriteTimeUtc(visualizer, new DateTime(2026, 1, int.Parse(contents)));
          VisualStudioHelper.CopyDebuggerVisualizer(new[] {visualizer, suppliedByVisualStudio}, visualizersDir);
          Assert.AreEqual(contents, File.ReadAllText(Path.Combine(visualizersDir, "Visualizer.exe")));
          Assert.AreEqual(contents, File.ReadAllText(Path.Combine(visualizersDir, @"net2.0\Visualizer.exe")));
        }
        Assert.AreEqual(2, Directory.GetFiles(visualizersDir, "*", SearchOption.AllDirectories).Length);
      }
      finally
      {
        Directory.Delete(root, true);
      }
    }

    /// <summary>
    ///   Guards against returning whichever installation the setup API lists first. Assumes the default install location.
    /// </summary>
    private static void AssertDirsBelongToVersion(VisualStudioVersion version, string versionFolder)
    {
      var commonDir = VisualStudioHelper.GetVisualStudioInstallationCommonDir(version);
      if (commonDir == null)
        Assert.Inconclusive($"{version} is not installed");
      StringAssert.Contains(commonDir, versionFolder);
      Assert.IsTrue(Directory.Exists(commonDir), commonDir);

      var visualizersDir = VisualStudioHelper.GetVisualStudioDebuggerVisualizersDir(version);
      StringAssert.Contains(visualizersDir, versionFolder);
      StringAssert.EndsWith(visualizersDir, @"Common7\Packages\Debugger\Visualizers");
    }
  }
}
