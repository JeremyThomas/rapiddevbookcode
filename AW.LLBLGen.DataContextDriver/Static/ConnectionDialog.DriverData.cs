using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using AW.Helper;
using LINQPad.Extensibility.DataContext;

namespace AW.LLBLGen.DataContextDriver.Static
{
  /// <summary>
  ///   What the driver keeps in a connection. In a file of its own, as the LINQPad 8 and 9 driver compiles it too.
  /// </summary>
  public partial class ConnectionDialog
  {
    /// <summary>
    ///   AdapterType
    /// </summary>
    public const string ElementNameAdapterType = "AdapterType";
    public const string ElementNameAdapterAssembly = "AdapterAssembly";

    /// <summary>
    ///   AdditionalAssemblies
    /// </summary>
    public const string ElementNameAdditionalAssemblies = "AdditionalAssemblies";
    public const string ElementNameAdditionalNamespaces = "AdditionalNamespaces";
    public const string ElementNameConnectionType = "ConnectionType";
    public const string ElementNameFactoryMethod = "FactoryMethod";
    public const string ElementNameFactoryType = "FactoryType";
    public const string ElementNameFactoryAssembly = "FactoryAssembly";
    public const string ElementNameUseFields = "UseFields";
    public const string ElementNameMembersUseSchema = "UseSchema";
    public const string ElementNameMembersTablePrefixesToGroupBy = "TablePrefixesToGroupBy";
    public const string ElementNameMembersTablePrefixDelimiterToGroupBy = "TablePrefixDelimiterToGroupBy";
    public const string ElementNameDisplayInGrid = "DisplayInGrid";
    private const string ElementNameMembersToExclude = "MembersToExclude";
    public const string FunctionMappingStoreMember = "FunctionMappingStoreMember";

    public static void UpGradeDriverDataElements(IConnectionInfo cxInfo)
    {
      var adaptertypeName = GetDriverDataValue(cxInfo, ElementNameAdapterType);
      if (String.IsNullOrEmpty(adaptertypeName))
        CreateElementIfNeeded(cxInfo, ElementNameConnectionType, ((int) LLBLConnectionType.SelfServicing).ToString());
      else if (adaptertypeName == cxInfo.DatabaseInfo.DbVersion)
      {
        CreateElementIfNeeded(cxInfo, ElementNameFactoryMethod, cxInfo.DatabaseInfo.Provider);
        CreateElementIfNeeded(cxInfo, ElementNameFactoryType, cxInfo.DatabaseInfo.DbVersion);
        CreateElementIfNeeded(cxInfo, ElementNameFactoryAssembly, cxInfo.CustomTypeInfo.CustomMetadataPath);
        CreateElementIfNeeded(cxInfo, ElementNameConnectionType, ((int) LLBLConnectionType.AdapterFactory).ToString());
        cxInfo.DatabaseInfo.Provider = null;
        cxInfo.DatabaseInfo.DbVersion = null;
        var xElement = cxInfo.DriverData.Element(ElementNameAdapterType);
        if (xElement != null) xElement.Value = String.Empty;
      }
      else
      {
        CreateElementIfNeeded(cxInfo, ElementNameAdapterType);
        CreateElementIfNeeded(cxInfo, ElementNameAdapterAssembly, cxInfo.CustomTypeInfo.CustomMetadataPath);
        CreateElementIfNeeded(cxInfo, ElementNameConnectionType, ((int) LLBLConnectionType.Adapter).ToString());
      }
      CreateElementIfNeeded(cxInfo, ElementNameUseFields, true.ToString());
      CreateElementIfNeeded(cxInfo, ElementNameDisplayInGrid, DisplayInGrid.ExcludeEntityBaseProperties.ToString());
      cxInfo.CustomTypeInfo.CustomMetadataPath = null;
      CreateElementIfNeeded(cxInfo, ElementNameAdditionalAssemblies);
      CreateElementIfNeeded(cxInfo, ElementNameAdditionalNamespaces);
      CreateElementIfNeeded(cxInfo, ElementNameMembersToExclude);
      CreateElementIfNeeded(cxInfo, ElementNameMembersUseSchema);
      CreateElementIfNeeded(cxInfo, ElementNameMembersTablePrefixesToGroupBy);
      CreateElementIfNeeded(cxInfo, ElementNameMembersTablePrefixDelimiterToGroupBy);
    }

    private static void CreateElementIfNeeded(IConnectionInfo cxInfo, string elementName, string defaultValue = null)
    {
      if (cxInfo.DriverData.Element(elementName) == null)
      {
        var xElement = new XElement(elementName);
        if (defaultValue != null)
          xElement.Value = defaultValue;
        cxInfo.DriverData.Add(xElement);
      }
    }

    internal static void SetDriverDataValue(IConnectionInfo connectionInfo, string elementName, string value)
    {
      CreateElementIfNeeded(connectionInfo, elementName, null);
      // ReSharper disable PossibleNullReferenceException
      connectionInfo.DriverData.Element(elementName).Value = value;
      // ReSharper restore PossibleNullReferenceException
    }

    internal static string GetDriverDataValue(IConnectionInfo cxInfo, string elementName)
    {
      var xElement = cxInfo.DriverData.Element(elementName);
      return xElement != null ? xElement.Value : null;
    }

    internal static IEnumerable<string> GetDriverDataStringValues(IConnectionInfo cxInfo, string elementName)
    {
      var xElement = cxInfo.DriverData.Element(elementName);
      if (xElement != null)
      {
        var xElements = xElement.Elements();
        if (xElements.Any())
          return xElements.Select(xe => xe.Value);
        if (!string.IsNullOrWhiteSpace(xElement.Value))
        {
          //var stringBuilder = new StringBuilder(xElement.Value);
          return xElement.Value.Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
        }
      }
      return Enumerable.Empty<string>();
    }

    internal static bool GetDriverDataBooleanValue(IConnectionInfo cxInfo, string elementName)
    {
      var usefieldsElement = GetDriverDataValue(cxInfo, elementName);
      return usefieldsElement == true.ToString(CultureInfo.InvariantCulture);
    }

    internal static IEnumerable<string> GetAdapterAssemblies(IConnectionInfo cxInfo)
    {
      return GeneralHelper.FilterByFileExists(GetDriverDataValue(cxInfo, ElementNameAdapterAssembly),
        GetDriverDataValue(cxInfo, ElementNameFactoryAssembly));
    }

    public static DisplayInGrid? GetHowToDisplayInGrid(IConnectionInfo cxInfo)
    {
      DisplayInGrid? howToDisplayInGrid = null;
      var useFieldsElement = cxInfo.DriverData.Element(ElementNameDisplayInGrid);
      if (useFieldsElement != null && !String.IsNullOrEmpty(useFieldsElement.Value))
        howToDisplayInGrid = useFieldsElement.Value.ToEnum<DisplayInGrid>();
      return howToDisplayInGrid;
    }

    internal static IEnumerable<string> GetMembersToExclude(IConnectionInfo cxInfo)
    {
      return GetDriverDataStringValues(cxInfo, ElementNameMembersToExclude);
    }
  }
}