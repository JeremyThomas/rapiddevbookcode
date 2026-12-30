using System.ComponentModel;

namespace AW.LLBLGen.DataContextDriver
{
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