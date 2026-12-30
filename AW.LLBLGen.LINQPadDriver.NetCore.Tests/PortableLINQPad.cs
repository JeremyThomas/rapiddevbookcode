using System;
using System.IO;
using System.Linq;
using AW.LLBLGen.DataContextDriver;
using AW.Test.Helpers;

namespace AW.LLBLGen.LINQPadDriver.NetCore.Tests
{
  /// <summary>
  ///   A copy of LINQPad with the driver, in the temporary folder, so that the tests don't use the user's drivers and connections.
  /// </summary>
  public sealed class PortableLINQPad : IDisposable
  {
    /// <param name="version">The major version of LINQPad.</param>
    public PortableLINQPad(int version)
    {
      var folderVariable = $"LINQPad{version}Folder";
      var source = Environment.GetEnvironmentVariable(folderVariable);
      if (string.IsNullOrEmpty(source))
        source = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), $"LINQPad{version}");
      Folder = Path.Combine(Path.GetTempPath(), $"{DriverName}.LPRun{version}Test");

      // The programs in the download without an installer have another name
      var suffix = new[] {"", "-x64"}.FirstOrDefault(s => File.Exists(Path.Combine(source, $"LPRun{version}{s}.exe")));
      if (suffix == null)
      {
        ReasonToSkip = $"LINQPad {version} is not in {source}. {folderVariable} can have another folder.";
        return;
      }
      var lpRunFileName = $"LPRun{version}{suffix}.exe";
      LPRunPath = Path.Combine(Folder, lpRunFileName);
      Dispose();
      Directory.CreateDirectory(Folder);
      foreach (var fileName in new[] {lpRunFileName, $"LINQPad{version}{suffix}.exe", "LINQPad.GUI.dll", "LINQPad.Runtime.dll"})
        File.Copy(Path.Combine(source, fileName), Path.Combine(Folder, fileName));

      // The driver's own output folder, as that is what users get. The one of the tests also has the models.
      // The release leaves out the LLBLGen runtime, see PackDriver in the driver's project
      var configuration = new DirectoryInfo(AppContext.BaseDirectory).Name;
      CopyFolder(Path.Combine(NorthwindDatabase.FindRepository(), DriverName, "bin", configuration),
        Path.Combine(Folder, "drivers", "DataContext", "NetCore", DriverName), "SD.LLBLGen.Pro.ORMSupportClasses.");
    }

    /// <remarks>
    ///   Not from the driver class, as LINQPad's DLLs aren't in the output folder.
    /// </remarks>
    public static string DriverName => typeof (ModelInspector).Assembly.GetName().Name;

    public string Folder { get; }

    public string LPRunPath { get; }

    /// <summary>
    ///   Null if this version of LINQPad is there.
    /// </summary>
    public string ReasonToSkip { get; }

    public void Dispose()
    {
      if (Directory.Exists(Folder))
        Directory.Delete(Folder, true);
    }

    private static void CopyFolder(string source, string target, string startOfNameToLeaveOut)
    {
      foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories).Where(f => !Path.GetFileName(f).StartsWith(startOfNameToLeaveOut)))
      {
        var targetFile = Path.Combine(target, Path.GetRelativePath(source, file));
        Directory.CreateDirectory(Path.GetDirectoryName(targetFile));
        File.Copy(file, targetFile, true);
      }
    }
  }
}
