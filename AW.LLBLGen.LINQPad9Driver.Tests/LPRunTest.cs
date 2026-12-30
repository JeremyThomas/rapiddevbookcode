using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AW.LLBLGen.DataContextDriver;
using AW.Test.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.SqlServer;

namespace AW.LLBLGen.LINQPad9Driver.Tests
{
  /// <summary>
  ///   Runs queries through LPRun9, the command line version of LINQPad 9, with a portable copy of LINQPad.
  ///   Runs the queries of the LINQPad 5 driver, which must give the same results.
  /// </summary>
  [TestClass]
  public class LPRunTest
  {
    private const int TimeoutMilliseconds = 60000;

    private const string AdventureWorks = "AdventureWorks";
    private const string Northwind = "Northwind";

    private static readonly string QueryFolder = Path.Combine(AppContext.BaseDirectory, "LPRun");

    private static readonly string LPRunFolder = Path.Combine(Path.GetTempPath(), DriverName + ".LPRunTest");

    private static string _reasonToSkip;

    /// <remarks>
    ///   Not from the driver class, as LINQPad's DLLs aren't in the output folder.
    /// </remarks>
    private static string DriverName => typeof (ModelInspector).Assembly.GetName().Name;

    [ClassInitialize]
    public static void CreatePortableLINQPad(TestContext testContext)
    {
      var linqPadFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LINQPad9");
      if (!File.Exists(Path.Combine(linqPadFolder, "LPRun9.exe")))
      {
        _reasonToSkip = "LINQPad 9 is not installed in " + linqPadFolder;
        return;
      }
      DeletePortableLINQPad();
      Directory.CreateDirectory(LPRunFolder);
      foreach (var fileName in new[] {"LPRun9.exe", "LINQPad9.exe", "LINQPad.GUI.dll", "LINQPad.Runtime.dll"})
        File.Copy(Path.Combine(linqPadFolder, fileName), Path.Combine(LPRunFolder, fileName));

      // The driver's own output folder, as that is what users get. The one of the tests also has the models
      var configuration = new DirectoryInfo(AppContext.BaseDirectory).Name;
      CopyFolder(Path.Combine(NorthwindDatabase.FindRepository(), DriverName, "bin", configuration),
        Path.Combine(LPRunFolder, "drivers", "DataContext", "NetCore", DriverName));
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
      AssertQueryOutput("AdventureWorksSelfServicing.linq", AdventureWorks,
        "State,Country",
        "California,United States");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void AdapterQueryReturnsData()
    {
      AssertQueryOutput("NorthwindAdapter.linq", Northwind,
        "CompanyName,City",
        "Around the Horn,London",
        "B's Beverages,London");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void SelfServicingQueriesReturnExpectedResults()
    {
      AssertQueryOutput("AdventureWorksQueries.linq", AdventureWorks,
        "Check,Result",
        "Filter on related entity,England",
        "Prefetch related entity,5",
        "Any on subtype with Contains,True",
        "Join gives the same as navigator,True",
        "Wrapped join with target-per-entity,Rowguid of Customer",
        "Wrapped join with subtype,Rowguid of Store",
        "Typed list with two joins to an entity,Right addresses",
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
      AssertQueryOutput("NorthwindQueries.linq", Northwind,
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

    [TestMethod, TestCategory("LINQPad")]
    public void ContainsWorksOnArrays()
    {
      AssertConnectionOutput("ArrayContains.linq", "NorthwindQueries.linq", Northwind, "",
        "Type,Same",
        "Int32,True",
        "Nullable,True",
        "String,True",
        "Not,True",
        "Date,True",
        "In memory,True");
    }

    [TestMethod, TestCategory("LINQPad")]
    [DataRow("AdventureWorksQueries.linq", AdventureWorks, "74,233,543")]
    [DataRow("NorthwindQueries.linq", Northwind, "13,32,88")]
    public void SchemaIsComplete(string connectionQueryFileName, string database, string expectedCounts)
    {
      AssertConnectionOutput("Schema.linq", connectionQueryFileName, database, "",
        "Tables,Links,FieldsWithSqlType", expectedCounts);
    }

    [TestMethod, TestCategory("LINQPad")]
    [DataRow("AdventureWorksQueries.linq", AdventureWorks, "Address.Where(a => a.City == \"London\").Take(2)")]
    [DataRow("NorthwindQueries.linq", Northwind, "Customer.Where(c => c.City == \"London\")")]
    public void SqlIsWritten(string connectionQueryFileName, string database, string query)
    {
      AssertConnectionOutput("SqlTranslation.linq", connectionQueryFileName, database, query,
        "HasSelect,HasParameterValue", "True,True");
    }

    [TestMethod, TestCategory("LINQPad")]
    [DataRow("AdventureWorksQueries.linq", AdventureWorks, "ProductCategory, c => c.Name", "ModifiedDate Name50 Rowguid")]
    [DataRow("NorthwindQueries.linq", Northwind, "Shipper, s => s.CompanyName", "CompanyName40 Phone24")]
    public void GridSavesChanges(string connectionQueryFileName, string database, string query, string expectedMembers)
    {
      AssertConnectionOutput("SaveChanges.linq", connectionQueryFileName, database, query,
        "Step,Result",
        "Members," + expectedMembers,
        "Not an entity,True",
        "Added,1",
        "Edited,1",
        "Readable,True",
        "Delete with a row that isn't there,InvalidOperationException",
        "Not deleted,1",
        "Edited after that,1",
        "Deleted,0",
        "Save a deleted row,InvalidOperationException");
    }

    /// <summary>
    ///   LPRun has no window, so the rows are written instead. It does make the controls, with their images.
    /// </summary>
    [TestMethod, TestCategory("LINQPad")]
    [DataRow("AdventureWorksQueries.linq", AdventureWorks, "ProductCategory.Where(c => c.Name == \"Bikes\").Select(c => c.Name)", "Bikes")]
    [DataRow("NorthwindQueries.linq", Northwind, "Shipper.Where(s => s.ShipperId == 1).Select(s => s.CompanyName)", "Speedy Express")]
    public void ControlsWriteDataWithoutWindow(string connectionQueryFileName, string database, string query, string expectedRow)
    {
      AssertConnectionOutput("Controls.linq", connectionQueryFileName, database, query,
        "Value",
        expectedRow,
        "The entity explorer needs a window.",
        "Id,ParentId,Name",
        "2,1,Child",
        "{",
        "  \"Id\": 3,",
        "  \"ParentId\": 1,",
        "  \"Name\": \"Inspected\"",
        "}");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void DialogFindsSelfServicingModel()
    {
      AssertConnectionOutput("Dialog.linq", "AdventureWorksQueries.linq", AdventureWorks, "",
        "Step,Type,ShownType,ConnectionType,Adapter,ShownAdapter,ShownMethod,Grid,Message",
        "Model,AW.Data.Linq.LinqMetaData,AW.Data.Linq.LinqMetaData,1,,,,UseEditableGrid,",
        @"Missing,,,1,,,,UseEditableGrid,C:\Missing.dll doesn't exist.",
        "Complete,AW.Data.Linq.LinqMetaData,AW.Data.Linq.LinqMetaData,1,,,,UseEditableGrid,",
        "Existing,AW.Data.Linq.LinqMetaData,AW.Data.Linq.LinqMetaData,1,,,,UseEditableGrid,");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void DialogFindsAdapterModel()
    {
      const string model = "Northwind.DAL.Linq.LinqMetaData,Northwind.DAL.Linq.LinqMetaData";
      const string adapter = "Northwind.DAL.SqlServer.DataAccessAdapter";
      AssertConnectionOutput("Dialog.linq", "NorthwindQueries.linq", Northwind, "",
        "Step,Type,ShownType,ConnectionType,Adapter,ShownAdapter,ShownMethod,Grid,Message",
        "Model," + model + ",2,,,,UseEditableGrid,",
        @"Missing,,,2,,,,UseEditableGrid,C:\Missing.dll doesn't exist.",
        "Complete," + model + ",2," + adapter + "," + adapter + ",,UseEditableGrid,",
        "Existing," + model + ",2," + adapter + "," + adapter + ",,UseEditableGrid,",
        "Factory," + model + ",3," + adapter + "," + typeof (AdapterFactory).FullName + "," + nameof(AdapterFactory.Create) + ",UseEditableGrid,");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void AdapterCanComeFromFactory()
    {
      SkipIfNotPossible(Northwind);
      var query = SetElement(ReadQuery("NorthwindAdapter.linq"), "ConnectionType", "3");
      query = query.Replace("</DriverData>", $"<FactoryAssembly>{typeof (AdapterFactory).Assembly.Location}</FactoryAssembly>" +
                                             $"<FactoryType>{typeof (AdapterFactory).FullName}</FactoryType>" +
                                             $"<FactoryMethod>{nameof(AdapterFactory.Create)}</FactoryMethod></DriverData>");
      AssertOutput("Factory.linq", SetElement(query, "AdapterAssembly", ""),
        "CompanyName,City",
        "Around the Horn,London",
        "B's Beverages,London");
    }

    /// <summary>
    ///   The connection string can be in the application's config file only.
    /// </summary>
    [TestMethod, TestCategory("LINQPad")]
    public void AdapterConnectionStringCanComeFromConfigFile()
    {
      SkipIfNotPossible(Northwind);
      AssertOutput("NorthwindConfig.linq", UseConfigFile("NorthwindAdapter.linq", DataAccessAdapter.ConnectionStringKeyName, NorthwindDatabase.ConnectionString),
        "CompanyName,City",
        "Around the Horn,London",
        "B's Beverages,London");
    }

    [TestMethod, TestCategory("LINQPad")]
    public void SelfServicingConnectionStringCanComeFromConfigFile()
    {
      SkipIfNotPossible(AdventureWorks);
      AssertOutput("AdventureWorksConfig.linq", UseConfigFile("AdventureWorksSelfServicing.linq", "Main.ConnectionString",
          $"data source={NorthwindDatabase.Server};initial catalog={AdventureWorks};integrated security=SSPI"),
        "State,Country",
        "California,United States");
    }

    private static string UseConfigFile(string queryFileName, string connectionStringName, string connectionString)
    {
      var configPath = Path.Combine(LPRunFolder, queryFileName + ".config");
      var config = XElement.Load(Path.Combine(QueryFolder, "Northwind.config"));
      config.Add(new XElement("connectionStrings",
        new XElement("add", new XAttribute("name", connectionStringName), new XAttribute("connectionString", connectionString))));
      config.Save(configPath);
      var query = SetElement(ReadQuery(queryFileName), "AppConfigPath", "");
      return SetElement(query, "CustomCxString", "").Replace("<DriverData>", $"<AppConfigPath>{configPath}</AppConfigPath><DriverData>");
    }

    private static string SetElement(string query, string elementName, string value)
    {
      return Regex.Replace(query, $"<{elementName}>.*</{elementName}>", value == "" ? "" : $"<{elementName}>{value}</{elementName}>");
    }

    private static void AssertQueryOutput(string queryFileName, string database, params string[] expectedLines)
    {
      SkipIfNotPossible(database);
      AssertOutput(queryFileName, ReadQuery(queryFileName), expectedLines);
    }

    /// <param name="queryFileName">The query, which is about the connection and has no header.</param>
    /// <param name="connectionQueryFileName">The query that has the connection.</param>
    /// <param name="database">The database.</param>
    /// <param name="innerQuery">Replaces {Query}.</param>
    /// <param name="expectedLines">The expected output.</param>
    private static void AssertConnectionOutput(string queryFileName, string connectionQueryFileName, string database, string innerQuery, params string[] expectedLines)
    {
      SkipIfNotPossible(database);
      const string endOfHeader = "</Query>";
      var connectionQuery = ReadQuery(connectionQueryFileName);
      var header = connectionQuery.Substring(0, connectionQuery.IndexOf(endOfHeader, StringComparison.Ordinal))
                   + "  <Namespace>LINQPad.Extensibility.DataContext</Namespace>" + Environment.NewLine + endOfHeader;
      AssertOutput(database + queryFileName, header + Environment.NewLine + Environment.NewLine + ReadQuery(queryFileName).Replace("{Query}", innerQuery), expectedLines);
    }

    private static string ReadQuery(string queryFileName)
    {
      var query = File.ReadAllText(Path.Combine(QueryFolder, queryFileName))
        .Replace("{DriverAssembly}", DriverName)
        .Replace("{ModelFolder}", AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar))
        .Replace("{QueryFolder}", QueryFolder)
        .Replace("{NorthwindConnectionString}", SecurityElement.Escape(NorthwindDatabase.ConnectionString));
      // LINQPad 9 finds a driver by its name only
      return Regex.Replace(query, " PublicKeyToken=\"[^\"]*\"", "");
    }

    /// <summary>
    ///   Checks the output and not only the exit code, as LPRun can return 0 without having run the query.
    /// </summary>
    private static void AssertOutput(string queryFileName, string query, params string[] expectedLines)
    {
      var queryPath = Path.Combine(LPRunFolder, queryFileName);
      File.WriteAllText(queryPath, query);
      var startInfo = new ProcessStartInfo(Path.Combine(LPRunFolder, "LPRun9.exe"), $"-format=csv \"{queryPath}\"")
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
          process.Kill(true);
          Assert.Fail($"LPRun9 didn't finish in {TimeoutMilliseconds} ms");
        }
        var allOutput = output.Result + error.Result;
        Assert.AreEqual(0, process.ExitCode, allOutput);
        var lines = output.Result.Split(new[] {'\r', '\n'}, StringSplitOptions.RemoveEmptyEntries);
        CollectionAssert.AreEqual(expectedLines, lines, "LPRun9 returned: " + allOutput);
      }
    }

    private static void SkipIfNotPossible(string database)
    {
      if (_reasonToSkip != null)
        Assert.Inconclusive(_reasonToSkip);
      try
      {
        var connectionString = database == Northwind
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

    private static void CopyFolder(string source, string target)
    {
      foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
      {
        var targetFile = Path.Combine(target, Path.GetRelativePath(source, file));
        Directory.CreateDirectory(Path.GetDirectoryName(targetFile));
        File.Copy(file, targetFile, true);
      }
    }
  }
}
