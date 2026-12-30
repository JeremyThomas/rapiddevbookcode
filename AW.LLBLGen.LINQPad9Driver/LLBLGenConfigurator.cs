using System;
using System.Data.SqlClient;
using System.Reflection;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.LLBLGen.DataContextDriver
{
  /// <summary>
  ///   Gives LLBLGen the settings that an application on .NET sets in code when it starts.
  /// </summary>
  internal static class LLBLGenConfigurator
  {
    private const string ConfigurationTypeName = "SD.LLBLGen.Pro.DQE.SqlServer.SQLServerDQEConfiguration";

    /// <param name="settings">The settings of the application's config file.</param>
    /// <param name="sqlServerDQE">The query engine that the model uses. It can be newer than the one of the driver.</param>
    public static void Configure(LLBLGenSettings settings, Assembly sqlServerDQE)
    {
      foreach (var connectionString in settings.ConnectionStrings)
        RuntimeConfiguration.AddConnectionString(connectionString.Key, connectionString.Value);
      var configurationType = sqlServerDQE.GetType(ConfigurationTypeName, true);
      typeof (LLBLGenConfigurator).GetMethod(nameof(ConfigureSqlServer), BindingFlags.NonPublic | BindingFlags.Static)
        .MakeGenericMethod(configurationType).Invoke(null, new object[] {settings});
    }

    private static void ConfigureSqlServer<TConfiguration>(LLBLGenSettings settings) where TConfiguration : DQEConfigurationBase, new()
    {
      RuntimeConfiguration.ConfigureDQE<TConfiguration>(configuration =>
      {
        dynamic sqlServer = configuration;
        sqlServer.AddDbProviderFactory(typeof (SqlClientFactory));
        foreach (var overwrite in settings.CatalogNameOverwrites)
          sqlServer.AddCatalogNameOverwrite(overwrite.Key, overwrite.Value);
        foreach (var overwrite in settings.SchemaNameOverwrites)
          sqlServer.AddSchemaNameOverwrite(overwrite.Key, overwrite.Value);
      });
    }
  }
}
