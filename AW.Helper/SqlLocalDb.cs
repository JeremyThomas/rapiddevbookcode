using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace AW.Helper
{
  /// <summary>
  ///   Lists the SQL Server LocalDB instances of the current user with LocalDB's own API.
  /// </summary>
  /// <remarks>
  ///   https://learn.microsoft.com/sql/relational-databases/express-localdb-instance-apis/sql-server-express-localdb-reference-instance-apis
  ///   The sizes and the calling convention are from msodbcsql.h.
  /// </remarks>
  internal static class SqlLocalDb
  {
    private const string InstalledVersionsKey = @"SOFTWARE\Microsoft\Microsoft SQL Server Local DB\Installed Versions";
    private const int MaxInstanceNameLength = 128;
    private const int MaxConnectionBufferSize = 260;
    private const int MaxSidLength = 186;
    private const int ErrorInsufficientBuffer = unchecked((int) 0x89C50114);

    /// <summary>
    ///   Gets the instances, or none if LocalDB isn't installed.
    /// </summary>
    public static IEnumerable<InstanceInfo> GetInstances()
    {
      var apiPath = GetApiPath();
      if (apiPath == null)
        return Enumerable.Empty<InstanceInfo>();

      // Not freed, as Windows returns the same module the next time
      var module = LoadLibrary(apiPath);
      if (module == IntPtr.Zero)
        throw new Win32Exception();
      var getInstanceInfo = GetFunction<LocalDBGetInstanceInfo>(module);
      return GetInstanceNames(GetFunction<LocalDBGetInstances>(module)).Select(name => GetInstance(getInstanceInfo, name)).ToList();
    }

    /// <summary>
    ///   Gets the API of the newest version, which also knows the instances of older ones. The registry view is the one of
    ///   the process, so the DLL has the same bitness.
    /// </summary>
    private static string GetApiPath()
    {
      if (!GeneralHelper.IsWindows)
        return null;
      using (var versionsKey = Registry.LocalMachine.OpenSubKey(InstalledVersionsKey))
      {
        if (versionsKey == null)
          return null;
        var newest = versionsKey.GetSubKeyNames()
          .OrderByDescending(name => Version.TryParse(name, out var version) ? version : new Version())
          .FirstOrDefault();
        if (newest == null)
          return null;
        using (var versionKey = versionsKey.OpenSubKey(newest))
          return versionKey?.GetValue("InstanceAPIPath") as string;
      }
    }

    private static IEnumerable<string> GetInstanceNames(LocalDBGetInstances getInstances)
    {
      const int nameSize = (MaxInstanceNameLength + 1) * sizeof(char);
      var count = 0;
      var result = getInstances(IntPtr.Zero, ref count);
      if (result != ErrorInsufficientBuffer)
        Marshal.ThrowExceptionForHR(result);
      if (count == 0)
        return Enumerable.Empty<string>();

      var buffer = Marshal.AllocHGlobal(count * nameSize);
      try
      {
        Marshal.ThrowExceptionForHR(getInstances(buffer, ref count));
        return Enumerable.Range(0, count).Select(i => Marshal.PtrToStringUni(buffer + i * nameSize)).ToList();
      }
      finally
      {
        Marshal.FreeHGlobal(buffer);
      }
    }

    private static InstanceInfo GetInstance(LocalDBGetInstanceInfo getInstanceInfo, string name)
    {
      var size = Marshal.SizeOf(typeof (InstanceInfo));
      Marshal.ThrowExceptionForHR(getInstanceInfo(name, out var info, size));
      return info;
    }

    private static T GetFunction<T>(IntPtr module) where T : class
    {
      var address = GetProcAddress(module, typeof (T).Name);
      if (address == IntPtr.Zero)
        throw new Win32Exception();
      return Marshal.GetDelegateForFunctionPointer<T>(address);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibrary(string fileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string name);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int LocalDBGetInstances(IntPtr instanceNames, ref int count);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int LocalDBGetInstanceInfo([MarshalAs(UnmanagedType.LPWStr)] string name, out InstanceInfo info, int size);

    /// <summary>
    ///   LocalDBInstanceInfo. LocalDB returns an error if the size isn't exactly right.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct InstanceInfo
    {
      private readonly int _size;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxInstanceNameLength + 1)] public readonly string Name;
      public readonly bool Exists;
      public readonly bool ConfigurationCorrupted;
      public readonly bool IsRunning;
      private readonly int _major;
      private readonly int _minor;
      private readonly int _build;
      private readonly int _revision;
      private readonly System.Runtime.InteropServices.ComTypes.FILETIME _lastStart;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxConnectionBufferSize)] private readonly string _connection;
      private readonly bool _isShared;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxInstanceNameLength + 1)] private readonly string _sharedName;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxSidLength + 1)] private readonly string _ownerSid;
      private readonly bool _isAutomatic;
    }
  }
}
