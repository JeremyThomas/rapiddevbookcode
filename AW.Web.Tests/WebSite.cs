using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Web.Tests
{
  /// <summary>
  ///   Runs one of the web applications in IIS Express. It runs a copy, so that the connection string can be changed.
  /// </summary>
  public sealed class WebSite
  {
    private const string DatabaseServer = @"(localdb)\MSSQLLocalDB";

    // The first request compiles the code that the pages share
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(3);

    public static readonly WebSite AdventureWorksDynamicData = new WebSite("AW Dynamic Data", "Main.ConnectionString");
    public static readonly WebSite NorthwindDynamicData = new WebSite(@"Northwind\Dynamic Data", "ConnectionString.SQL Server (SqlClient)");
    public static readonly WebSite ListIISApps = new WebSite(@"WebSites\ListIISApps");
    public static readonly WebSite WebDbEditor = new WebSite("AW.WebDbEditor", "Main.ConnectionString");

    public static readonly WebSite NorthwindMvc = new WebSite(@"Northwind\Clients\Web\GH.Northwind.Web", "ConnectionString.SQL Server (SqlClient)")
    {
      _solution = "Northwind.sln"
    };

    private static readonly string[] SkippedFolders = {"obj", ".vs"};

    private readonly string _folder;
    private readonly string _connectionStringName;
    private readonly Lazy<Uri> _address;
    private readonly StringBuilder _output = new StringBuilder();
    private string _solution = "main solution";
    private Process _process;

    private WebSite(string folder, string connectionStringName = null)
    {
      _folder = folder;
      _connectionStringName = connectionStringName;
      _address = new Lazy<Uri>(Start);
    }

    /// <summary>
    ///   The address of the home page. Starts the site if it isn't running.
    /// </summary>
    public Uri Address
    {
      get { return _address.Value; }
    }

    public static void StopAll()
    {
      foreach (var site in new[] {AdventureWorksDynamicData, NorthwindDynamicData, ListIISApps, WebDbEditor, NorthwindMvc})
        site.Stop();
    }

    private void Stop()
    {
      if (_process == null) return;
      if (!_process.HasExited)
      {
        _process.Kill();
        _process.WaitForExit();
      }
      _process.Dispose();
      _process = null;
    }

    private Uri Start()
    {
      var iisExpress = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"IIS Express\iisexpress.exe");
      if (!File.Exists(iisExpress)) throw new AssertInconclusiveException("IIS Express is not installed.");

      var path = CopySite();
      var address = new Uri($"http://localhost:{GetFreePort()}/");
      _process = new Process
      {
        StartInfo = new ProcessStartInfo(iisExpress, $"/path:\"{path}\" /port:{address.Port} /systray:false")
        {
          UseShellExecute = false,
          CreateNoWindow = true,
          RedirectStandardOutput = true,
          RedirectStandardError = true
        }
      };
      _process.OutputDataReceived += AppendOutput;
      _process.ErrorDataReceived += AppendOutput;
      _process.Start();
      _process.BeginOutputReadLine();
      _process.BeginErrorReadLine();
      WaitUntilRunning(address);
      return address;
    }

    private void AppendOutput(object sender, DataReceivedEventArgs e)
    {
      lock (_output) _output.AppendLine(e.Data);
    }

    private void WaitUntilRunning(Uri address)
    {
      var stopwatch = Stopwatch.StartNew();
      using (var client = new HttpClient {Timeout = StartTimeout})
        while (true)
          try
          {
            // Any answer will do. If it is an error page, the tests show which one
            client.GetAsync(address).GetAwaiter().GetResult().Dispose();
            return;
          }
          catch (HttpRequestException) when (!_process.HasExited && stopwatch.Elapsed < StartTimeout)
          {
            Thread.Sleep(200);
          }
          catch (Exception e)
          {
            Stop();
            lock (_output) throw new InvalidOperationException($"{_folder} didn't start. IIS Express wrote:\r\n{_output}", e);
          }
    }

    /// <summary>
    ///   Updates the copy of the site. It leaves files that haven't changed alone, so that ASP.NET doesn't compile them again.
    /// </summary>
    private string CopySite()
    {
      var source = Path.Combine(FindRepository(), _folder);
      var bin = new DirectoryInfo(Path.Combine(source, "bin"));
      if (!bin.Exists || !bin.EnumerateFiles("AW.Helper.dll").Any())
        throw new AssertInconclusiveException($"{_folder} hasn't been built. Build the {_solution} first.");

      var target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sites", Path.GetFileName(_folder) + (_folder.StartsWith("Northwind") ? " Northwind" : null));
      var copied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      CopyFolder(new DirectoryInfo(source), target, copied);
      foreach (var file in Directory.GetFiles(target, "*", SearchOption.AllDirectories).Where(f => !copied.Contains(f)))
        File.Delete(file);
      return target;
    }

    private void CopyFolder(DirectoryInfo source, string target, ISet<string> copied)
    {
      Directory.CreateDirectory(target);
      foreach (var file in source.GetFiles())
      {
        var targetFile = new FileInfo(Path.Combine(target, file.Name));
        copied.Add(targetFile.FullName);
        if (IsRootConfig(file))
        {
          WriteTestConfig(file.FullName, targetFile.FullName);
          continue;
        }
        if (targetFile.Exists && targetFile.LastWriteTimeUtc == file.LastWriteTimeUtc) continue;
        file.CopyTo(targetFile.FullName, true);
        targetFile.Attributes = FileAttributes.Normal;
      }
      foreach (var folder in source.GetDirectories().Where(d => !SkippedFolders.Contains(d.Name, StringComparer.OrdinalIgnoreCase)))
        CopyFolder(folder, Path.Combine(target, folder.Name), copied);
    }

    private bool IsRootConfig(FileInfo file)
    {
      return file.Name.Equals("web.config", StringComparison.OrdinalIgnoreCase)
             && file.DirectoryName.EndsWith(_folder, StringComparison.OrdinalIgnoreCase);
    }

    private void WriteTestConfig(string source, string target)
    {
      var config = XDocument.Load(source, LoadOptions.PreserveWhitespace);
      // Compile only the pages that are visited. A folder of AW.WebDbEditor has hundreds, which takes over a minute
      config.Root.Element("system.web").Element("compilation").SetAttributeValue("batch", false);
      if (_connectionStringName != null) ChangeDatabaseServer(config);

      // Writing the file makes ASP.NET compile everything again
      var text = config.ToString(SaveOptions.DisableFormatting);
      if (!File.Exists(target) || File.ReadAllText(target) != text) File.WriteAllText(target, text);
    }

    private void ChangeDatabaseServer(XContainer config)
    {
      var setting = config.Descendants("add").Single(e => (string) e.Attribute("key") == _connectionStringName || (string) e.Attribute("name") == _connectionStringName);
      var value = setting.Attribute("connectionString") ?? setting.Attribute("value");
      value.Value = new SqlConnectionStringBuilder(value.Value) {DataSource = DatabaseServer}.ConnectionString;
    }

    internal static string FindRepository()
    {
      var folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
      while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Directory.Packages.props")))
        folder = folder.Parent;
      if (folder == null) throw new DirectoryNotFoundException("The tests must run from a folder in the repository.");
      return folder.FullName;
    }

    private static int GetFreePort()
    {
      var listener = new TcpListener(IPAddress.Loopback, 0);
      listener.Start();
      try
      {
        return ((IPEndPoint) listener.LocalEndpoint).Port;
      }
      finally
      {
        listener.Stop();
      }
    }
  }
}
