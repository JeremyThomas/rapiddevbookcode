using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using AW.LLBLGen.DataContextDriver.Static;
using LINQPad.Extensibility.DataContext;

namespace AW.LLBLGen.DataContextDriver
{
  /// <summary>
  ///   What the connection dialog shows. It writes every change to the connection, which LINQPad drops if the user cancels.
  /// </summary>
  /// <remarks>
  ///   The properties for a chosen item ignore null, as a ComboBox sets that when its items change.
  /// </remarks>
  internal class ConnectionViewModel : INotifyPropertyChanged
  {
    private readonly IConnectionInfo _connection;

    public ConnectionViewModel(IConnectionInfo connection, bool isNewConnection)
    {
      _connection = connection;
      if (isNewConnection)
        SetValue(ConnectionDialog.ElementNameUseFields, true.ToString());
      // Before the upgrade, as that chooses LINQPad's grid
      if (ConnectionDialog.GetHowToDisplayInGrid(connection) == null)
        HowToDisplayInGrid = LLBLGenStaticDriver.DefaultDisplayInGrid;
      if (!isNewConnection)
        ConnectionDialog.UpGradeDriverDataElements(connection);
      LoadModel(false);
      LoadAdapterAssembly(false);
    }

    public event PropertyChangedEventHandler PropertyChanged;

    /// <summary>
    ///   What is wrong with the choices, or null.
    /// </summary>
    public string Message { get; private set; }

    #region Model

    public string ModelPath
    {
      get => _connection.CustomTypeInfo.CustomAssemblyPath;
      set
      {
        _connection.CustomTypeInfo.CustomAssemblyPath = value;
        LoadModel(true);
      }
    }

    public string[] QueryableTypes { get; private set; } = Array.Empty<string>();

    public string QueryableType
    {
      get => _connection.CustomTypeInfo.CustomTypeName;
      set => _connection.CustomTypeInfo.CustomTypeName = value ?? QueryableType;
    }

    private LLBLConnectionType ConnectionType
    {
      get => Enum.TryParse<LLBLConnectionType>(GetValue(ConnectionDialog.ElementNameConnectionType), out var type) ? type : LLBLConnectionType.Unknown;
      set => SetValue(ConnectionDialog.ElementNameConnectionType, ((int) value).ToString());
    }

    public bool NeedsAdapter => ConnectionType == LLBLConnectionType.Adapter || UsesFactory;

    /// <param name="isNewModel">Also choose a type and the kind of connection. Otherwise keep what the connection has.</param>
    private void LoadModel(bool isNewModel)
    {
      QueryableTypes = Array.Empty<string>();
      Inspect(ModelPath, inspector =>
      {
        QueryableTypes = inspector.GetQueryableTypes();
        if (!isNewModel)
          return;
        ConnectionType = !inspector.IsAdapterModel() ? LLBLConnectionType.SelfServicing : UsesFactory ? LLBLConnectionType.AdapterFactory : LLBLConnectionType.Adapter;
      });
      if (isNewModel)
        QueryableType = QueryableTypes.Length == 1 ? QueryableTypes[0] : "";
      OnAllPropertiesChanged();
    }

    #endregion

    #region Adapter

    public bool UsesFactory
    {
      get => ConnectionType == LLBLConnectionType.AdapterFactory;
      set
      {
        ConnectionType = value ? LLBLConnectionType.AdapterFactory : LLBLConnectionType.Adapter;
        LoadAdapterAssembly(false);
      }
    }

    private string AssemblyElement => UsesFactory ? ConnectionDialog.ElementNameFactoryAssembly : ConnectionDialog.ElementNameAdapterAssembly;
    private string TypeElement => UsesFactory ? ConnectionDialog.ElementNameFactoryType : ConnectionDialog.ElementNameAdapterType;

    /// <summary>
    ///   The assembly with the adapter, or with the factory that makes it.
    /// </summary>
    public string AdapterPath
    {
      get => GetValue(AssemblyElement);
      set
      {
        SetValue(AssemblyElement, value);
        LoadAdapterAssembly(true);
      }
    }

    public string[] AdapterTypes { get; private set; } = Array.Empty<string>();

    public string AdapterType
    {
      get => GetValue(TypeElement);
      set
      {
        if (value == null || value == AdapterType)
          return;
        SetValue(TypeElement, value);
        LoadAdapterType(true);
        OnAllPropertiesChanged();
      }
    }

    public string[] FactoryMethods { get; private set; } = Array.Empty<string>();

    public string FactoryMethod
    {
      get => GetValue(ConnectionDialog.ElementNameFactoryMethod);
      set => SetValue(ConnectionDialog.ElementNameFactoryMethod, value ?? FactoryMethod);
    }

    private void LoadAdapterAssembly(bool isNewAssembly)
    {
      AdapterTypes = Array.Empty<string>();
      if (NeedsAdapter)
      {
        Inspect(AdapterPath, inspector => AdapterTypes = UsesFactory ? inspector.GetFactoryTypes() : inspector.GetAdapterTypes());
        if (isNewAssembly)
          SetValue(TypeElement, AdapterTypes.Length == 1 ? AdapterTypes[0] : "");
        if (Message == null)
          LoadAdapterType(isNewAssembly);
      }
      OnAllPropertiesChanged();
    }

    private void LoadAdapterType(bool isNewType)
    {
      FactoryMethods = Array.Empty<string>();
      if (string.IsNullOrEmpty(AdapterType))
        return;
      Inspect(AdapterPath, inspector =>
      {
        if (UsesFactory)
          FactoryMethods = inspector.GetFactoryMethods(AdapterType);
        else if (isNewType)
          SetValue(ConnectionDialog.FunctionMappingStoreMember, inspector.GetFunctionMappingStoreMember(AdapterType));
      });
      if (UsesFactory && isNewType)
        FactoryMethod = FactoryMethods.Length == 1 ? FactoryMethods[0] : "";
    }

    private void Inspect(string assemblyPath, Action<ModelInspector> inspect)
    {
      Message = null;
      if (string.IsNullOrWhiteSpace(assemblyPath))
        return;
      if (!File.Exists(assemblyPath))
      {
        Message = $"{assemblyPath} doesn't exist.";
        return;
      }
      try
      {
        using (var inspector = new ModelInspector(assemblyPath))
          inspect(inspector);
      }
      catch (Exception e)
      {
        // Anything can be wrong with a file that the user chose, and the dialog must stay open to choose another one
        Message = e.Message;
      }
    }

    #endregion

    #region Database

    public string ConnectionString
    {
      get => _connection.DatabaseInfo.CustomCxString;
      set => _connection.DatabaseInfo.CustomCxString = value;
    }

    public bool EncryptConnectionString
    {
      get => _connection.DatabaseInfo.EncryptCustomCxString;
      set => _connection.DatabaseInfo.EncryptCustomCxString = value;
    }

    public string ConfigPath
    {
      get => _connection.AppConfigPath;
      set
      {
        _connection.AppConfigPath = value;
        OnAllPropertiesChanged();
      }
    }

    #endregion

    #region Display

    public string DisplayName
    {
      get => _connection.DisplayName;
      set => _connection.DisplayName = value;
    }

    public bool UseFields
    {
      get => ConnectionDialog.GetDriverDataBooleanValue(_connection, ConnectionDialog.ElementNameUseFields);
      set => SetValue(ConnectionDialog.ElementNameUseFields, value.ToString());
    }

    public bool UseSchema
    {
      get => ConnectionDialog.GetDriverDataBooleanValue(_connection, ConnectionDialog.ElementNameMembersUseSchema);
      set => SetValue(ConnectionDialog.ElementNameMembersUseSchema, value.ToString());
    }

    public string TablePrefixes
    {
      get => GetLines(ConnectionDialog.ElementNameMembersTablePrefixesToGroupBy);
      set => SetValue(ConnectionDialog.ElementNameMembersTablePrefixesToGroupBy, value);
    }

    public string TablePrefixDelimiter
    {
      get => GetValue(ConnectionDialog.ElementNameMembersTablePrefixDelimiterToGroupBy);
      set => SetValue(ConnectionDialog.ElementNameMembersTablePrefixDelimiterToGroupBy, value);
    }

    public KeyValuePair<DisplayInGrid, string>[] GridChoices { get; } =
    {
      new KeyValuePair<DisplayInGrid, string>(DisplayInGrid.UseEditableGrid, "The driver's grid, where entities can be edited"),
      new KeyValuePair<DisplayInGrid, string>(DisplayInGrid.UseEditableGridPaged, "The driver's grid, with 10 rows on a page"),
      new KeyValuePair<DisplayInGrid, string>(DisplayInGrid.ExcludeEntityBaseProperties, "LINQPad's grid, without the properties of the LLBLGen base classes"),
      new KeyValuePair<DisplayInGrid, string>(DisplayInGrid.AllProperties, "LINQPad's grid, with all properties")
    };

    public DisplayInGrid HowToDisplayInGrid
    {
      get => ConnectionDialog.GetHowToDisplayInGrid(_connection) ?? LLBLGenStaticDriver.DefaultDisplayInGrid;
      set => SetValue(ConnectionDialog.ElementNameDisplayInGrid, value.ToString());
    }

    #endregion

    #region Additional

    public string AdditionalAssemblies
    {
      get => GetLines(ConnectionDialog.ElementNameAdditionalAssemblies);
      set => SetLines(ConnectionDialog.ElementNameAdditionalAssemblies, "Assembly", value);
    }

    public string AdditionalNamespaces
    {
      get => GetLines(ConnectionDialog.ElementNameAdditionalNamespaces);
      set => SetLines(ConnectionDialog.ElementNameAdditionalNamespaces, "Namespace", value);
    }

    #endregion

    /// <summary>
    ///   Gets what the connection still needs, or null if it is complete.
    /// </summary>
    public string GetMissing()
    {
      if (string.IsNullOrEmpty(QueryableType))
        return "Choose the assembly with the model, and its LinqMetaData class.";
      if (NeedsAdapter && string.IsNullOrEmpty(AdapterType))
        return UsesFactory ? "Choose the class with the factory method." : "Choose the assembly with the adapter, and its class.";
      if (UsesFactory && string.IsNullOrEmpty(FactoryMethod))
        return "Choose the factory method.";
      if (string.IsNullOrWhiteSpace(ConnectionString) && string.IsNullOrWhiteSpace(ConfigPath))
        return "Enter a connection string, or choose a config file that has one.";
      return null;
    }

    public bool Validate()
    {
      Message = GetMissing();
      OnAllPropertiesChanged();
      return Message == null;
    }

    private string GetValue(string elementName)
    {
      return ConnectionDialog.GetDriverDataValue(_connection, elementName);
    }

    private void SetValue(string elementName, string value)
    {
      ConnectionDialog.SetDriverDataValue(_connection, elementName, value ?? "");
    }

    private string GetLines(string elementName)
    {
      return string.Join(Environment.NewLine, ConnectionDialog.GetDriverDataStringValues(_connection, elementName));
    }

    private void SetLines(string elementName, string childName, string value)
    {
      SetValue(elementName, "");
      _connection.DriverData.Element(elementName).ReplaceNodes(SplitLines(value).Select(line => new XElement(childName, line)));
    }

    private static IEnumerable<string> SplitLines(string value)
    {
      return value.Split('\r', '\n').Select(line => line.Trim()).Where(line => line.Length > 0).Distinct();
    }

    /// <summary>
    ///   One choice can change most of the others.
    /// </summary>
    private void OnAllPropertiesChanged()
    {
      PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }
  }
}
