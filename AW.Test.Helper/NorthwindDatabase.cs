using System;
using System.Data.SqlClient;
using System.IO;

namespace AW.Test.Helpers
{
  /// <summary>
  ///   The Northwind of this worktree: Databases\Local\NORTHWND.MDF, a copy of Databases\NORTHWND.MDF that Git ignores.
  ///   LocalDB changes the files that it attaches, and upgrades them to its own version, so it doesn't get the original.
  /// </summary>
  /// <remarks>
  ///   The test projects that use this compile it themselves.
  ///   The generated SQL has the catalog name of the model, so LLBLGen also needs an empty overwrite of that name.
  /// </remarks>
  internal static class NorthwindDatabase
  {
    public const string Server = @"(localdb)\MSSQLLocalDB";

    private const string FileName = "NORTHWND.MDF";

    /// <summary>
    ///   Attaches the database when it is first used. That includes the upgrade, so it can take longer than the default timeout.
    /// </summary>
    public static string ConnectionString
    {
      get
      {
        return new SqlConnectionStringBuilder
        {
          DataSource = Server, AttachDBFilename = Path.Combine(CreateIfMissing(), FileName), IntegratedSecurity = true, ConnectTimeout = 60
        }.ConnectionString;
      }
    }

    /// <summary>
    ///   Makes |DataDirectory| in a connection string the folder of the database.
    /// </summary>
    public static void SetDataDirectory()
    {
      AppDomain.CurrentDomain.SetData("DataDirectory", CreateIfMissing());
    }

    /// <returns>The folder of the database</returns>
    private static string CreateIfMissing()
    {
      var databases = Path.Combine(FindRepository(), "Databases");
      var folder = Path.Combine(databases, "Local");
      var file = Path.Combine(folder, FileName);
      if (!File.Exists(file))
      {
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(databases, FileName), file);
        File.SetAttributes(file, FileAttributes.Normal);
      }
      return folder;
    }

    public static string FindRepository()
    {
      var folder = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
      while (folder != null && !File.Exists(Path.Combine(folder.FullName, "Directory.Packages.props")))
        folder = folder.Parent;
      if (folder == null) throw new DirectoryNotFoundException("The tests must run from a folder in the repository.");
      return folder.FullName;
    }
  }
}
