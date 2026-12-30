using System.Data.SqlClient;
using System.Diagnostics;
using AW.Test.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.SqlServer;
using SD.LLBLGen.Pro.DQE.SqlServer;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.NetStandard.Tests
{
  [TestClass]
  public static class TestSetup
  {
    private const string AdventureWorks = "Data Source=" + NorthwindDatabase.Server + ";Initial Catalog=AdventureWorks;Integrated Security=True";

    /// <summary>
    ///   The .NET Standard build of LLBLGen reads no config file, so everything is set in code.
    /// </summary>
    [AssemblyInitialize]
    public static void ConfigureLLBLGen(TestContext context)
    {
      RuntimeConfiguration.AddConnectionString("Main.ConnectionString", AdventureWorks);
      RuntimeConfiguration.AddConnectionString(DataAccessAdapter.ConnectionStringKeyName, NorthwindDatabase.ConnectionString);
      RuntimeConfiguration.ConfigureDQE<SQLServerDQEConfiguration>(configuration => configuration
        .SetTraceLevel(TraceLevel.Warning)
        // The generated SQL has the catalog name of the model. This makes it use the database in the connection string
        .AddCatalogNameOverwrite("Northwind", "")
        .AddDbProviderFactory(typeof (SqlClientFactory)));
    }
  }
}
