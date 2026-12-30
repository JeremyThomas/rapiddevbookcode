using System.Data.SqlClient;
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.SqlServer;
using SD.LLBLGen.Pro.DQE.SqlServer;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.NetStandard.Tests
{
  [TestClass]
  public static class TestSetup
  {
    /// <summary>
    ///   The .NET Standard build of LLBLGen reads no config file, so everything is set in code.
    /// </summary>
    [AssemblyInitialize]
    public static void ConfigureLLBLGen(TestContext context)
    {
      RuntimeConfiguration.AddConnectionString("Main.ConnectionString", GetConnectionString("AdventureWorks"));
      RuntimeConfiguration.AddConnectionString(DataAccessAdapter.ConnectionStringKeyName, GetConnectionString("Northwind"));
      RuntimeConfiguration.ConfigureDQE<SQLServerDQEConfiguration>(configuration => configuration
        .SetTraceLevel(TraceLevel.Warning)
        .AddDbProviderFactory(typeof (SqlClientFactory)));
    }

    private static string GetConnectionString(string database)
    {
      return $@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog={database};Integrated Security=True";
    }
  }
}
