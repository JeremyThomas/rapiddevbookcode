using System;
using System.IO;
using System.Xml.Linq;

namespace AW.Web.Tests
{
  /// <summary>
  ///   A configuration for IIS Express with known applications, for ListIISApps to list.
  /// </summary>
  internal static class IISExpressHome
  {
    public const string WorkingApplication = "/Working";

    /// <summary>
    ///   Has a connection string with an attribute that isn't valid.
    /// </summary>
    public const string InvalidApplication = "/Invalid";

    private const string WorkingConfig = @"<configuration>
  <configSections>
    <sectionGroup name=""groupWithOneSection"">
      <section name=""onlySection"" type=""System.Configuration.AppSettingsSection, System.Configuration, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a"" />
    </sectionGroup>
  </configSections>
  <groupWithOneSection>
    <onlySection><add key=""a"" value=""b"" /></onlySection>
  </groupWithOneSection>
  <connectionStrings>
    <add name=""Main"" connectionString=""Data Source=Nowhere"" providerName=""System.Data.SqlClient"" />
  </connectionStrings>
</configuration>";

    private const string InvalidConfig = @"<configuration>
  <connectionStrings>
    <add nme=""Main"" connectionString=""Data Source=Nowhere"" />
  </connectionStrings>
</configuration>";

    public static string Create()
    {
      var home = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IISExpressHome");
      var config = Path.Combine(home, "config");
      Directory.CreateDirectory(config);
      var templates = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"IIS Express\config\templates\PersonalWebServer");
      foreach (var file in Directory.GetFiles(templates))
        File.Copy(file, Path.Combine(config, Path.GetFileName(file)), true);

      var hostConfigPath = Path.Combine(config, "applicationhost.config");
      var hostConfig = XDocument.Load(hostConfigPath);
      var sites = hostConfig.Root.Element("system.applicationHost").Element("sites");
      sites.Elements("site").Remove();
      sites.AddFirst(new XElement("site", new XAttribute("name", "Test site"), new XAttribute("id", 1),
        CreateApplication(home, "/", "<configuration />"),
        CreateApplication(home, WorkingApplication, WorkingConfig),
        CreateApplication(home, InvalidApplication, InvalidConfig),
        new XElement("bindings", new XElement("binding", new XAttribute("protocol", "http"), new XAttribute("bindingInformation", ":8080:localhost")))));
      hostConfig.Save(hostConfigPath);
      return home;
    }

    private static XElement CreateApplication(string home, string path, string webConfig)
    {
      var folder = Path.Combine(home, "Applications", path == "/" ? "Root" : path.TrimStart('/'));
      Directory.CreateDirectory(folder);
      File.WriteAllText(Path.Combine(folder, "web.config"), webConfig);
      return new XElement("application", new XAttribute("path", path), new XAttribute("applicationPool", "Clr4IntegratedAppPool"),
        new XElement("virtualDirectory", new XAttribute("path", "/"), new XAttribute("physicalPath", folder)));
    }
  }
}
