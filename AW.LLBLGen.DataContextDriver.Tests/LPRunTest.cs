using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Xml.Linq;
using AW.LLBLGen.DataContextDriver.Static;
using AW.Test.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.LLBLGen.DataContextDriver.Tests
{
  /// <summary>
  ///   Runs queries through LPRun, the command line version of LINQPad 5, to test that the driver loads in the real
  ///   LINQPad, connects and returns data. The other driver tests mock LINQPad's side.
  /// </summary>
  /// <remarks>
  ///   Uses a portable copy of LINQPad, which looks for drivers in a folder beside LINQPad.exe. That way it tests the driver
  ///   that was just built, and doesn't touch the drivers installed for the user.
  /// </remarks>
  [TestClass]
  public class LPRunTest
  {
    private const int TimeoutMilliseconds = 60000;

    /// <summary>
    ///   LLBLGen 5.0 and 5.1 return the wrong field when a join is projected twice, one of the joined entities is a
    ///   target-per-entity supertype and both have a field with the same name. It's correct from LLBLGen 5.2,
    ///   where this should be "Rowguid of Customer".
    ///   See https://www.llblgen.com/tinyforum/Thread/24546, also for the next two.
    /// </summary>
    private const string WrappedJoinResult = "Rowguid of SalesOrderHeader";

    /// <summary>The same for a subtype. Should be "Rowguid of Store" from LLBLGen 5.2.6.</summary>
    private const string WrappedSubtypeJoinResult = "Rowguid of SalesOrderHeader";

    /// <summary>The same for joining an entity twice. Should be "Right addresses" from LLBLGen 5.2.5.</summary>
    private const string TypedListWithTwoJoinsResult = "Wrong shipping address";

    private static readonly string OutputFolder = AppDomain.CurrentDomain.BaseDirectory;

    private static readonly string QueryFolder = Path.Combine(OutputFolder, "LPRun");

    /// <summary>
    ///   Not below OutputFolder, as LINQPad's long driver folder names could then exceed the maximum path length.
    /// </summary>
    private static readonly string LPRunFolder = Path.Combine(Path.GetTempPath(), typeof (LLBLGenStaticDriver).Assembly.GetName().Name + ".LPRunTest");

    private static readonly string ModelFolder = Path.Combine(LPRunFolder, "Model");

    /// <summary>
    ///   Not deployed with the driver, so that LINQPad loads the model's version of it.
    /// </summary>
    private const string LLBLGenRuntimeFileName = "SD.LLBLGen.Pro.ORMSupportClasses.dll";

    /// <summary>
    ///   The number of tables, links, and fields with a SQL type.
    /// </summary>
    private const string SchemaColumns = "Tables,Links,FieldsWithSqlType";

    private static string _reasonToSkip;

    [ClassInitialize]
    public static void CreatePortableLINQPad(TestContext testContext)
    {
      var linqPadFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "LINQPad5");
      if (!File.Exists(Path.Combine(linqPadFolder, "LPRun.exe")))
      {
        _reasonToSkip = "LINQPad 5 is not installed in " + linqPadFolder;
        return;
      }
      DeletePortableLINQPad();
      CopyFiles(linqPadFolder, LPRunFolder, "LPRun.exe*", "LINQPad.exe*");

      var driver = typeof (LLBLGenStaticDriver).Assembly.GetName();
      var driverFolder = string.Format(@"drivers\DataContext\4.6\{0} ({1})", driver.Name, PublicKeyToken);
      CopyFiles(OutputFolder, Path.Combine(LPRunFolder, driverFolder), "*.dll");
      File.Delete(Path.Combine(LPRunFolder, driverFolder, LLBLGenRuntimeFileName));

      // Not OutputFolder itself, as that has the LINQPad.exe the driver was compiled with.
      // LINQPad would load it instead of its own and then exit without running the query or reporting an error.
      CopyFiles(OutputFolder, ModelFolder, "*.dll");
    }

    [ClassCleanup]
    public static void DeletePortableLINQPad()
    {
      if (Directory.Exists(LPRunFolder))
        Directory.Delete(LPRunFolder, true);
    }

    [TestMethod, TestCategory("LINQPad")]
    public void SelfServicingQueryReturnsData()
    {
      AssertQueryOutput("AdventureWorksSelfServicing.linq", "AdventureWorks",
        "State,Country",
        "California,United States");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void AdapterQueryReturnsData()
    {
      AssertQueryOutput("NorthwindAdapter.linq", "Northwind",
        "CompanyName,City",
        "Around the Horn,London",
        "B's Beverages,London");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void SelfServicingQueriesReturnExpectedResults()
    {
      AssertQueryOutput("AdventureWorksQueries.linq", "AdventureWorks",
        "Check,Result",
        "Filter on related entity,England",
        "Prefetch related entity,5",
        "Any on subtype with Contains,True",
        "Join gives the same as navigator,True",
        "Wrapped join with target-per-entity," + WrappedJoinResult,
        "Wrapped join with subtype," + WrappedSubtypeJoinResult,
        "Typed list with two joins to an entity," + TypedListWithTwoJoinsResult,
        "Left join with DefaultIfEmpty,True",
        "Nested query on the same entity,5",
        "Projection over many navigators,5",
        "Include fields,True",
        "QuerySpec,3",
        "Nested Any,True",
        "Classic SelfServicing fetch,True");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void AdapterQueriesReturnExpectedResults()
    {
      AssertQueryOutput("NorthwindQueries.linq", "Northwind",
        "Check,Result",
        "Count per entity,True",
        "Nested aggregates,True",
        "Group by part of a date,True",
        "Intersect of the same entity,0",
        "Intersect and Except,True",
        "Distinct on primary keys,True",
        "Prefetch many to many,True",
        "Prefetch self join,True",
        "Page of view models,10",
        "Fetch excluded fields,True",
        "Same entity in two predicates,True",
        "Left join finds missing rows,True",
        "Projection to ValueTuple,True",
        "Conditional date arithmetic,True");
    }

    /// <summary>
    ///   LINQPad reads the schema in another AppDomain than the one that runs queries, and resolves the LLBLGen runtime
    ///   differently there. With the wrong version the schema is empty or gives an error, while queries still work.
    /// </summary>
    [TestMethod, TestCategory("LINQPad")]
    public void SelfServicingSchemaIsComplete()
    {
      AssertConnectionOutput("Schema.linq", "AdventureWorksQueries.linq", "AdventureWorks",
        SchemaColumns, "74,233,543");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void AdapterSchemaIsComplete()
    {
      AssertConnectionOutput("Schema.linq", "NorthwindQueries.linq", "Northwind",
        SchemaColumns, "13,32,88");
    }

    /// <summary>
    ///   LINQPad's main window uses the driver in an AppDomain without the LLBLGen runtime.
    /// </summary>
    [TestMethod, TestCategory("LINQPad")]
    public void DriverGivesConnectionWithoutRuntime()
    {
      AssertConnectionOutput("DriverDomain.linq", "NorthwindQueries.linq", "Northwind",
        "Connection", "SqlConnection");
    }

    /// <summary>
    ///   Checks the output and not only the exit code, as LPRun can return 0 without having run the query.
    /// </summary>
    private static void AssertQueryOutput(string queryFileName, string database, params string[] expectedLines)
    {
      if (_reasonToSkip != null)
        Assert.Inconclusive(_reasonToSkip);
      SkipIfDatabaseIsMissing(database);

      var queryPath = Path.Combine(LPRunFolder, queryFileName);
      File.WriteAllText(queryPath, ReadQuery(queryFileName));
      AssertOutput(queryPath, expectedLines);
    }

    /// <param name="queryFileName">The query, which is about a connection instead of using it.</param>
    /// <param name="connectionQueryFileName">The query that has the connection.</param>
    /// <param name="database">The database.</param>
    /// <param name="expectedLines">The expected output.</param>
    private static void AssertConnectionOutput(string queryFileName, string connectionQueryFileName, string database, params string[] expectedLines)
    {
      if (_reasonToSkip != null)
        Assert.Inconclusive(_reasonToSkip);
      SkipIfDatabaseIsMissing(database);

      var query = ReadQuery(connectionQueryFileName);
      var header = XElement.Parse(query.Substring(0, query.IndexOf("</Query>", StringComparison.Ordinal) + "</Query>".Length));
      var connectionPath = Path.Combine(LPRunFolder, database + ".connection.xml");
      header.Element("Connection").Save(connectionPath);
      var queryPath = Path.Combine(LPRunFolder, database + queryFileName);
      File.WriteAllText(queryPath, ReadQuery(queryFileName).Replace("{ConnectionPath}", connectionPath));
      AssertOutput(queryPath, expectedLines);
    }

    private static string ReadQuery(string queryFileName)
    {
      return File.ReadAllText(Path.Combine(QueryFolder, queryFileName))
        .Replace("{DriverAssembly}", typeof (LLBLGenStaticDriver).Assembly.GetName().Name)
        .Replace("{DriverPublicKeyToken}", PublicKeyToken)
        .Replace("{ModelFolder}", ModelFolder)
        .Replace("{QueryFolder}", QueryFolder)
        .Replace("{NorthwindConnectionString}", SecurityElement.Escape(NorthwindDatabase.ConnectionString));
    }

    private static void AssertOutput(string queryPath, params string[] expectedLines)
    {

      var startInfo = new ProcessStartInfo(Path.Combine(LPRunFolder, "LPRun.exe"), string.Format("-format=csv \"{0}\"", queryPath))
      {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
      };
      using (var process = Process.Start(startInfo))
      {
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(TimeoutMilliseconds))
        {
          process.Kill();
          Assert.Fail($"LPRun didn't finish in {TimeoutMilliseconds} ms");
        }
        var allOutput = output.Result + error.Result;
        Assert.AreEqual(0, process.ExitCode, allOutput);
        var lines = output.Result.Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
        CollectionAssert.AreEqual(expectedLines, lines, "LPRun returned: " + allOutput);
      }
    }

    private static void SkipIfDatabaseIsMissing(string database)
    {
      try
      {
        var connectionString = database == "Northwind"
          ? NorthwindDatabase.ConnectionString
          : $"data source={NorthwindDatabase.Server};initial catalog={database};integrated security=SSPI";
        using (var connection = new SqlConnection(connectionString))
          connection.Open();
      }
      catch (SqlException e)
      {
        Assert.Inconclusive($"Can't open the {database} database on LocalDB: {e.Message}");
      }
    }

    private static string PublicKeyToken
    {
      get { return string.Concat(typeof (LLBLGenStaticDriver).Assembly.GetName().GetPublicKeyToken().Select(b => b.ToString("x2"))); }
    }

    private static void CopyFiles(string sourceFolder, string targetFolder, params string[] patterns)
    {
      Directory.CreateDirectory(targetFolder);
      foreach (var file in patterns.SelectMany(pattern => Directory.GetFiles(sourceFolder, pattern)))
        File.Copy(file, Path.Combine(targetFolder, Path.GetFileName(file)), true);
    }
  }
}
