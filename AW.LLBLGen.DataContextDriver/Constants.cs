using System.ComponentModel;

namespace AW.LLBLGen.DataContextDriver
{
  internal static class Constants
  {
    public const string Author = "Jeremy Thomas";
    public const string AssemblyCompany = Author;
    private const string CopyrightYear = "2018";
    public const string DriverName = "LLBLGen Pro, any version (AW)";
    public const string Name = DriverName + " (v" + AssemblyVersion + ")";
    public const string AssemblyCopyright = "Copyright " + CopyrightYear + " " + Author;
    public const string AssemblyProduct = "AW LLBLGen typed data context driver";
    public const string AssemblyDescription = "LINQPad typed data context driver for any version of LLBLGen Pro from 4.2";
    private const string MajorVersion = "4";
    private const string MinorVersion = "0";
    private const string Version = MajorVersion + "." + MinorVersion;
    public const string AssemblyVersion = Version + ".0.0";
  }

  public enum DisplayInGrid
  {
    [Description("Exclude EntityBase Properties")]
    ExcludeEntityBaseProperties,
    [Description("Default LINQPad behavior")]
    AllProperties,
    [Description("Use the Editable Data Grid included with the driver, rather than the LINQPad ExplorerGrid")]
    UseEditableGrid,
    [Description("Use the Editable Data Grid with a page size of 10")]
    UseEditableGridPaged
  }
}