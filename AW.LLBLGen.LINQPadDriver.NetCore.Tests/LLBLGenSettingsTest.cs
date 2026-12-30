using System.IO;
using System.Linq;
using AW.LLBLGen.DataContextDriver;
using AW.Test.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.Linq;
using Northwind.DAL.SqlServer;
using SD.LLBLGen.Pro.DQE.SqlServer;

namespace AW.LLBLGen.LINQPadDriver.NetCore.Tests
{
  [TestClass]
  public class LLBLGenSettingsTest
  {
    [TestMethod, TestCategory("No database")]
    public void ReadsConfigFile()
    {
      var settings = Load(".config", @"<configuration>
  <connectionStrings><add name=""Named"" connectionString=""Data Source=A""/></connectionStrings>
  <appSettings><add key=""Main.ConnectionString"" value=""Data Source=B""/><add key=""Other"" value=""C""/></appSettings>
  <sqlServerCatalogNameOverwrites><add key=""Northwind"" value=""""/></sqlServerCatalogNameOverwrites>
  <sqlServerSchemaNameOverwrites><add key=""dbo"" value=""other""/></sqlServerSchemaNameOverwrites>
</configuration>");
      CollectionAssert.AreEqual(new[] {"Named=Data Source=A", "Main.ConnectionString=Data Source=B"}, settings.ConnectionStrings.Select(s => s.Key + "=" + s.Value).ToArray());
      Assert.AreEqual("", settings.CatalogNameOverwrites["Northwind"]);
      Assert.AreEqual("other", settings.SchemaNameOverwrites["dbo"]);
    }

    [TestMethod, TestCategory("No database")]
    public void ReadsJsonFile()
    {
      var settings = Load(".json", @"{ // A comment
  ""Logging"": {}, ""ConnectionStrings"": { ""Named"": ""Data Source=A"" }, }");
      Assert.AreEqual("Data Source=A", settings.ConnectionStrings["Named"]);
    }

    [TestMethod, TestCategory("No database")]
    [DataRow(null)]
    [DataRow("")]
    public void NoFileHasNoSettings(string path)
    {
      Assert.IsEmpty(LLBLGenSettings.Load(path).ConnectionStrings);
    }

    /// <summary>
    ///   Twice, as LINQPad can use a process for more than one query.
    /// </summary>
    [TestMethod, TestCategory("Northwind")]
    public void LLBLGenUsesSettings()
    {
      var settings = new LLBLGenSettings();
      settings.ConnectionStrings[DataAccessAdapter.ConnectionStringKeyName] = NorthwindDatabase.ConnectionString;
      settings.CatalogNameOverwrites["Northwind"] = "";
      for (var i = 0; i < 2; i++)
      {
        LLBLGenConfigurator.Configure(settings, typeof (SQLServerDQEConfiguration).Assembly);
        using (var adapter = new DataAccessAdapter())
          Assert.AreEqual(91, new LinqMetaData(adapter).Customer.Count());
      }
    }

    private static LLBLGenSettings Load(string extension, string content)
    {
      var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + extension);
      File.WriteAllText(path, content);
      try
      {
        return LLBLGenSettings.Load(path);
      }
      finally
      {
        File.Delete(path);
      }
    }
  }
}
