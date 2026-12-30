using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;

namespace AW.LLBLGen.DataContextDriver
{
  /// <summary>
  ///   The LLBLGen settings in an application's config file. LLBLGen reads that itself on .NET Framework, but not on .NET.
  /// </summary>
  internal class LLBLGenSettings
  {
    public Dictionary<string, string> ConnectionStrings { get; } = new Dictionary<string, string>();
    public Dictionary<string, string> CatalogNameOverwrites { get; } = new Dictionary<string, string>();
    public Dictionary<string, string> SchemaNameOverwrites { get; } = new Dictionary<string, string>();

    /// <param name="path">A .config file, or a JSON file such as appsettings.json. Without one there are no settings.</param>
    public static LLBLGenSettings Load(string path)
    {
      var settings = new LLBLGenSettings();
      if (string.IsNullOrWhiteSpace(path))
        return settings;
      if (Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
        settings.AddJson(File.ReadAllText(path));
      else
        settings.AddXml(XDocument.Load(path).Root);
      return settings;
    }

    private void AddJson(string json)
    {
      using (var document = JsonDocument.Parse(json, new JsonDocumentOptions {CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true}))
        if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings))
          foreach (var connectionString in connectionStrings.EnumerateObject())
            ConnectionStrings[connectionString.Name] = connectionString.Value.GetString();
    }

    private void AddXml(XElement configuration)
    {
      foreach (var add in Entries(configuration, "connectionStrings"))
        ConnectionStrings[(string) add.Attribute("name")] = (string) add.Attribute("connectionString");
      foreach (var add in Entries(configuration, "appSettings"))
        // Such as Main.ConnectionString, the default of a generated model
        if (((string) add.Attribute("key")).Contains("ConnectionString", StringComparison.OrdinalIgnoreCase))
          ConnectionStrings[(string) add.Attribute("key")] = (string) add.Attribute("value");
      foreach (var add in Entries(configuration, "sqlServerCatalogNameOverwrites"))
        CatalogNameOverwrites[(string) add.Attribute("key")] = (string) add.Attribute("value");
      foreach (var add in Entries(configuration, "sqlServerSchemaNameOverwrites"))
        SchemaNameOverwrites[(string) add.Attribute("key")] = (string) add.Attribute("value");
    }

    private static IEnumerable<XElement> Entries(XElement configuration, string section)
    {
      return configuration.Elements(section).Elements("add");
    }
  }
}
