using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Setup.Configuration;
using Microsoft.Win32;

namespace AW.Helper
{
  /// <summary>
  ///   Represents the several visual studio versions.
  ///   Internally the value is stored as the VS internal number multiplied by 10 (eg: VS2010 is 100 since it's internal
  ///   version number is 10.0)
  /// </summary>
  public enum VisualStudioVersion
  {
    // ReSharper disable InconsistentNaming
    VS2026 = 180,
    VS2022 = 170,
    VS2019 = 160,
    VS2017 = 150,
    VS2015 = 140,
    VS2013 = 120,
    VS2012 = 110,
    VS2010 = 100,
    VS2008 = 90,
    VS2005 = 80,
    VSNet2003 = 71,
    VSNet2002 = 70,
    Other = 0
  }

// ReSharper restore InconsistentNaming

  /// <summary>
  ///   Gets the installation path of a given VS version.
  ///   http://pascoal.net/2011/04/getting-visual-studio-installation-directory/
  ///   Versions before 2017 are found through the registry or the VSxxxCOMNTOOLS environment variable, 2017 and later
  ///   through the Visual Studio setup API because they no longer register an InstallDir.
  /// </summary>
  public static class VisualStudioHelper
  {
    private static string _visualStudioInstallationCommonDir;

    /// <summary>
    ///   Gets the installation (Common7) directory of a given Visual Studio Version
    /// </summary>
    /// <param name="version">Visual Studio Version</param>
    /// <returns>Null if not installed the installation directory otherwise</returns>
    public static string GetVisualStudioInstallationCommonDir(VisualStudioVersion version)
    {
      return GetVisualStudioInstallationCommonDirs(version).FirstOrDefault();
    }

    /// <summary>
    ///   Gets the Common7 directory of every installed instance of a given Visual Studio version. Since 2017 several
    ///   editions of the same version can be installed side by side.
    /// </summary>
    private static IEnumerable<string> GetVisualStudioInstallationCommonDirs(VisualStudioVersion version)
    {
      var registryKeyString = GetRegistryKeyString(version, Environment.Is64BitProcess);

      using (var localMachineKey = Registry.LocalMachine.OpenSubKey(registryKeyString))
        if (localMachineKey != null)
        {
          var installDirIde = Convert.ToString(localMachineKey.GetValue("InstallDir"));
          var ideLength = @"/IDE".Length;
          if (installDirIde.Length > ideLength)
            return new[] {installDirIde.Remove(installDirIde.Length - ideLength, ideLength)}; //Remove /IDE
        }

      var vscomntoolsDir = Environment.GetEnvironmentVariable("VS" + (int) version + "COMNTOOLS");
      if (vscomntoolsDir != null)
      {
        var toolsLength = @"/Tools".Length;
        return new[] {vscomntoolsDir.Remove(vscomntoolsDir.Length - toolsLength, toolsLength)};
      }

      return version < VisualStudioVersion.VS2017
        ? Enumerable.Empty<string>()
        : GetSetupInstances()
          .Where(instance => IsVersion(instance.GetInstallationVersion(), version))
          .Select(instance => Path.Combine(instance.GetInstallationPath(), "Common7"))
          .Where(Directory.Exists)
          .ToList();
    }

    private static bool IsVersion(string installationVersion, VisualStudioVersion version)
    {
      Version parsedVersion;
      return Version.TryParse(installationVersion, out parsedVersion) && parsedVersion.Major == GetMajorVersion(version);
    }

    private static IEnumerable<ISetupInstance> GetSetupInstances()
    {
      var enumInstances = ((ISetupConfiguration2) GetQuery()).EnumAllInstances();
      var instances = new ISetupInstance[1];
      int fetched;
      enumInstances.Next(1, instances, out fetched);
      while (fetched > 0)
      {
        yield return instances[0];
        enumInstances.Next(1, instances, out fetched);
      }
    }

    // ReSharper disable once InconsistentNaming
    private const int REGDB_E_CLASSNOTREG = unchecked((int)0x80040154);

    private const string MicrosoftVisualstudioDebuggerVisualizersAssemblyName = "Microsoft.VisualStudio.DebuggerVisualizers";

    [DllImport("Microsoft.VisualStudio.Setup.Configuration.Native.dll", ExactSpelling = true, PreserveSig = true)]
    private static extern int GetSetupConfiguration(
    [MarshalAs(UnmanagedType.Interface), Out] out ISetupConfiguration configuration,
    IntPtr reserved);

    private static ISetupConfiguration GetQuery()
    {
      try
      {
        // Try to CoCreate the class object.
        return new SetupConfiguration();
      }
      catch (COMException ex) when (ex.HResult == REGDB_E_CLASSNOTREG)
      {
        // Try to get the class object using app-local call.
        ISetupConfiguration query;
        var result = GetSetupConfiguration(out query, IntPtr.Zero);

        if (result < 0)
        {
          throw new COMException("Failed to get query", result);
        }

        return query;
      }
    }

    private static string GetRegistryKeyString(VisualStudioVersion version, bool is64BitProcess)
    {
      var registryKeyString = String.Format(@"SOFTWARE{0}Microsoft\VisualStudio\{1}",
        is64BitProcess ? @"\Wow6432Node\" : "\\",
        GetVersionNumber(version));
      return registryKeyString;
    }

    /// <summary>
    ///   Gets the all users visualizers directory of a given Visual Studio version, preferring an installation where that
    ///   directory exists.
    /// </summary>
    /// <returns>Null if that version is not installed</returns>
    public static string GetVisualStudioDebuggerVisualizersDir(VisualStudioVersion version)
    {
      var visualizersDirs = GetVisualStudioInstallationCommonDirs(version)
        .Select(commonDir => Path.Combine(commonDir, @"Packages\Debugger\Visualizers"))
        .ToList();
      return visualizersDirs.FirstOrDefault(Directory.Exists) ?? visualizersDirs.FirstOrDefault();
    }

    /// <summary>
    ///   Gets the name of the Visual Studio folder in the user's documents, eg: "Visual Studio 2022".
    ///   From 2026 the folder is named after the internal version instead of the year, eg: "Visual Studio 18".
    /// </summary>
    public static string GetVisualStudioUserDirName(VisualStudioVersion version)
    {
      return version >= VisualStudioVersion.VS2026
        ? "Visual Studio " + GetMajorVersion(version)
        : version.EnumToString().Replace("VS", "Visual Studio");
    }

    internal static string GetVisualStudioUserDir(VisualStudioVersion version)
    {
      //HKEY_CURRENT_USER\Software\Microsoft\VisualStudio\11.0
      var registryKeyString = GetRegistryKeyString(version, false);

      string visualStudioUserDir;
      using (var currentUserKey = Registry.CurrentUser.OpenSubKey(registryKeyString))
        if (currentUserKey != null)
        {
          var visualStudioLocation = Convert.ToString(currentUserKey.GetValue("VisualStudioLocation"));
          visualStudioUserDir = Environment.ExpandEnvironmentVariables(visualStudioLocation);
          if (Directory.Exists(visualStudioUserDir))
            return visualStudioUserDir;
        }
      visualStudioUserDir = String.Format("{0}\\{1}", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), GetVisualStudioUserDirName(version));
      return Directory.Exists(visualStudioUserDir) ? visualStudioUserDir : null;
    }

    public static string GetVisualStudioDebuggerVisualizersUserDir(VisualStudioVersion version)
    {
      var visualStudioUserDir = GetVisualStudioUserDir(version);
      if (String.IsNullOrWhiteSpace(visualStudioUserDir))
        return "Visualizers Dir not found";
      var visualStudioDebuggerVisualizersUserDir = visualStudioUserDir + @"\Visualizers";
      if (!Directory.Exists(visualStudioDebuggerVisualizersUserDir))
        return String.Format("Visualizers Dir, <{0}>, not found", visualStudioDebuggerVisualizersUserDir);
      return visualStudioDebuggerVisualizersUserDir;
    }

    /// <summary>
    ///   Gets the version number as used by Visual Studio to identify it's version internally.
    ///   eg: Visual Studio 2010 is 10.0 and Visual Studio 2008 is 9.0
    /// </summary>
    /// <param name="version">Visual Studio Version</param>
    /// <returns>A string with the VS internal number version</returns>
    private static string GetVersionNumber(VisualStudioVersion version)
    {
      if (version == VisualStudioVersion.Other)
        throw new Exception("Not supported version");
      return GetMajorVersion(version).ToString("00.0", CultureInfo.InvariantCulture);
    }

    private static int GetMajorVersion(VisualStudioVersion version)
    {
      return (int) version / 10;
    }

    public static VisualStudioVersion GetVisualStudioVersion(Assembly microsoftVisualStudioDebuggerVisualizersAssembly)
    {
      return GetVisualStudioVersion(microsoftVisualStudioDebuggerVisualizersAssembly.GetName(), microsoftVisualStudioDebuggerVisualizersAssembly);
    }

    public static VisualStudioVersion GetVisualStudioVersion(AssemblyName assemblyName, object visualStudioDebuggerVisualizersAssembly = null)
    {
      return GetVisualStudioVersion(assemblyName.Version.Major, visualStudioDebuggerVisualizersAssembly??assemblyName);
    }

    public static VisualStudioVersion GetVisualStudioVersion(int productMajorPart, object visualStudioDebuggerVisualizersAssembly)
    {
      var visualStudioVersion = GetVisualStudioVersion(productMajorPart);
      if (visualStudioVersion == VisualStudioVersion.Other)
        throw new Exception(string.Format("Not supported version: {0} from {1}", productMajorPart, visualStudioDebuggerVisualizersAssembly));
      return visualStudioVersion;
    }

    public static VisualStudioVersion GetVisualStudioVersion(int versionNumber)
    {
      var enumType = typeof(VisualStudioVersion);
      if (Enum.IsDefined(enumType, versionNumber))
        return (VisualStudioVersion) versionNumber;
      versionNumber = versionNumber * 10;
      if (Enum.IsDefined(enumType, versionNumber))
        return (VisualStudioVersion) versionNumber;
      //GeneralHelper.EnumAsEnumerable<VisualStudioVersion>().FirstOrDefault()
      return VisualStudioVersion.Other;
    }

    public static string InstallDebuggerVisualizer(string debuggerVisualizerFileName, string debuggerVisualizerSourceDir, VisualStudioVersion visualStudioVersion)
    {
      string result = null;
      var debuggerVisualizersDir = GetVisualStudioDebuggerVisualizersDir(visualStudioVersion);
      if (Directory.Exists(debuggerVisualizersDir) && Directory.Exists(debuggerVisualizerSourceDir))
      {
        var source = Path.Combine(debuggerVisualizerSourceDir, debuggerVisualizerFileName);
        if (File.Exists(source))
          CopyDebuggerVisualizer(new[] {source}, debuggerVisualizersDir);
        else
          result = source + " does not exist";
      }
      else
        result = String.Format("{0} or {1} does not exist", debuggerVisualizersDir, debuggerVisualizerSourceDir);
      if (result != null)
        Trace.WriteLine(result);
      return result;
    }

    /// <summary>
    ///   Copies a visualizer and its dependencies to a Visualizers directory, overwriting files that are different.
    /// </summary>
    /// <remarks>
    ///   Since VS 2019 the debugger side is loaded from the directory itself, but the side that runs in the .NET Framework
    ///   program being debugged is loaded from its net2.0 sub directory. Our visualizers have both sides in one assembly.
    /// </remarks>
    /// <see cref="https://learn.microsoft.com/visualstudio/debugger/how-to-install-a-visualizer" />
    /// <exception cref="DirectoryNotFoundException">visualizersDir does not exist.</exception>
    public static void CopyDebuggerVisualizer(IEnumerable<string> fileNames, string visualizersDir)
    {
      if (!Directory.Exists(visualizersDir))
        throw new DirectoryNotFoundException(visualizersDir + " does not exist");
      // Visual Studio supplies its own version of this assembly
      var sources = fileNames.Where(f => !MicrosoftVisualstudioDebuggerVisualizersAssemblyName.Equals(Path.GetFileNameWithoutExtension(f), StringComparison.OrdinalIgnoreCase)).ToList();
      foreach (var targetDir in new[] {visualizersDir, Path.Combine(visualizersDir, "net2.0")})
      {
        Directory.CreateDirectory(targetDir);
        foreach (var source in sources)
        {
          var target = Path.Combine(targetDir, Path.GetFileName(source));
          // The dates are the same if it was copied from this source
          if (!File.Exists(target) || File.GetLastWriteTimeUtc(source) != File.GetLastWriteTimeUtc(target))
            File.Copy(source, target, true);
        }
      }
    }

    public static string GetDebuggerVisualizerSourceDir(Assembly assembly)
    {
      var debuggerVisualizerSourceDir = "";
      try
      {
        var location = assembly.Location;
        debuggerVisualizerSourceDir = Path.GetDirectoryName(location);
      }
      catch (NotSupportedException ex)
      {
        Debug.WriteLine(ex.Message);
      }
      return debuggerVisualizerSourceDir;
    }

    public static void AddAssemblyResolver(Assembly executingAssembly)
    {
      var debuggerVisualizersAssemblyName = executingAssembly.GetReferencedAssemblies()
        .FirstOrDefault(a => a.Name.Equals(MicrosoftVisualstudioDebuggerVisualizersAssemblyName));
      var visualStudioVersion = GetVisualStudioVersion(debuggerVisualizersAssemblyName);
      _visualStudioInstallationCommonDir = GetVisualStudioInstallationCommonDir(visualStudioVersion);

      var currentDomain = AppDomain.CurrentDomain;
      currentDomain.AssemblyResolve += LoadFromReferenceAssemblies;
    }

    private static Assembly LoadFromReferenceAssemblies(object sender, ResolveEventArgs args)
    {
      if (args.Name.Contains(MicrosoftVisualstudioDebuggerVisualizersAssemblyName))
      {
        var assemblyPath = _visualStudioInstallationCommonDir + @"\IDE\ReferenceAssemblies\v2.0";
        if (!Directory.Exists(assemblyPath))
          return null;
        var assembly = MetaDataHelper.LoadFrom(assemblyPath, args.Name);
        return assembly;
      }
      return null;
    }
  }
}