using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Interop;
using AW.Helper;
using AW.Helper.LLBL;
using AW.LLBLGen.DataContextDriver.Queries;
using AW.Winforms.Helpers.LLBL;
using LINQPad;
using LINQPad.Extensibility.DataContext;

namespace AW.LLBLGen.DataContextDriver.Static
{
  /// <summary>
  ///   Queries models of LLBLGen 5.3 and later. LINQPad uses it in different processes for the connection dialog, the schema and queries.
  /// </summary>
  /// <remarks>
  ///   The driver comes with the LLBLGen runtime it is compiled with. LINQPad uses the model's instead if that is newer, so the driver
  ///   has to be compiled with the oldest version it supports.
  /// </remarks>
  public partial class LLBLGenStaticDriver : StaticDataContextDriver
  {
    private const string HelperAssembly = "AW.Helper.LLBL.dll";
    private const string HelperNamespace = "AW.Helper.LLBL";
    private const string WinFormsHelperAssembly = "AW.Winforms.Helpers.dll";
    private const string WinFormsHelperLLBLAssembly = "AW.Winforms.Helpers.LLBL.dll";
    private const string SqlServerDQE = "SD.LLBLGen.Pro.DQE.SqlServer.dll";

    /// <summary>
    ///   LINQPad on macOS has no WinForms, which the editable grid needs.
    /// </summary>
    internal static readonly DisplayInGrid DefaultDisplayInGrid = OperatingSystem.IsWindows() ? DisplayInGrid.UseEditableGrid : DisplayInGrid.ExcludeEntityBaseProperties;

    private IReadOnlyCollection<string> _membersToExclude = Array.Empty<string>();
    private IConnectionInfo _connectionInfo;

    public override string Name => "LLBLGen Pro 5.3 and later (AW)";

    public override string Author => "Jeremy Thomas";

    public override string GetConnectionDescription(IConnectionInfo cxInfo)
    {
      return new[] {cxInfo.CustomTypeInfo.CustomTypeName, cxInfo.DatabaseInfo.GetDatabaseDescription(), cxInfo.AppConfigPath}.JoinAsString(" - ");
    }

    public override bool ShowConnectionDialog(IConnectionInfo cxInfo, ConnectionDialogOptions dialogOptions)
    {
      var dialog = new ConnectionDialog(cxInfo, dialogOptions.IsNewConnection);
      new WindowInteropHelper(dialog).Owner = dialogOptions.Owner;
      return dialog.ShowDialog() == true;
    }

    public override IEnumerable<string> GetAssembliesToAdd(IConnectionInfo cxInfo)
    {
      return new[] {ModelInspector.RuntimeName + ".dll", "AW.Helper.dll", WinFormsHelperAssembly, WinFormsHelperLLBLAssembly, typeof (ArrayExtensions).Assembly.GetName().Name + ".dll"}
        .Concat(CanUseHelper(cxInfo) ? new[] {HelperAssembly} : Array.Empty<string>())
        .Union(ConnectionDialog.GetDriverDataStringValues(cxInfo, ConnectionDialog.ElementNameAdditionalAssemblies))
        .Union(ConnectionDialog.GetAdapterAssemblies(cxInfo));
    }

    public override IEnumerable<string> GetNamespacesToAdd(IConnectionInfo cxInfo)
    {
      return new[]
        {
          "SD.LLBLGen.Pro.ORMSupportClasses",
          "SD.LLBLGen.Pro.LinqSupportClasses",
          "SD.LLBLGen.Pro.QuerySpec",
          "LLBLGen.Linq.Prefetch",
          "AW.Helper",
          typeof (CustomVisualizers).Namespace,
          typeof (ArrayExtensions).Namespace
        }
        .Concat(CanUseHelper(cxInfo) ? new[] {HelperNamespace} : Array.Empty<string>())
        .Union(ConnectionDialog.GetDriverDataStringValues(cxInfo, ConnectionDialog.ElementNameAdditionalNamespaces));
    }

    /// <summary>
    ///   Its PrefetchExtensions makes With ambiguous when the runtime has one too, and a query can't choose between them.
    /// </summary>
    private static bool CanUseHelper(IConnectionInfo cxInfo)
    {
      return !ModelInspector.HasOwnPrefetchExtensions(cxInfo.CustomTypeInfo.CustomAssemblyPath);
    }

    public override IEnumerable<string> GetNamespacesToRemove(IConnectionInfo cxInfo)
    {
      return new[] {"System.Data.Linq", "System.Data.SqlClient", "System.Data.Linq.SqlClient"};
    }

    public override DbProviderFactory GetProviderFactory(IConnectionInfo cxInfo)
    {
      return SqlClientFactory.Instance;
    }

    public override ICustomMemberProvider GetCustomDisplayMemberProvider(object objectToWrite)
    {
      return LLBLMemberProvider.CreateCustomDisplayMemberProviderIfNeeded(objectToWrite, _membersToExclude);
    }

    /// <summary>
    ///   For LINQPad's own grid.
    /// </summary>
    public override SaveChangesAdapter CreateSaveChangesAdapter(Type elementType, object dataSource, object elementSample, object parent)
    {
      return EntitySaveChangesAdapter.Create(elementType, () => LLBLGenDriverHelper.GetAdapter(_connectionInfo));
    }

    public override List<ExplorerItem> GetSchema(IConnectionInfo cxInfo, Type customType)
    {
      ConfigureLLBLGen(cxInfo);
      return ConnectionDialog.GetDriverDataBooleanValue(cxInfo, ConnectionDialog.ElementNameUseFields)
        ? LLBLGenDriverHelper.GetSchemaFromEntities(cxInfo, customType,
          ConnectionDialog.GetDriverDataBooleanValue(cxInfo, ConnectionDialog.ElementNameMembersUseSchema),
          ConnectionDialog.GetDriverDataStringValues(cxInfo, ConnectionDialog.ElementNameMembersTablePrefixesToGroupBy),
          ConnectionDialog.GetDriverDataValue(cxInfo, ConnectionDialog.ElementNameMembersTablePrefixDelimiterToGroupBy))
        : LLBLGenDriverHelper.GetSchemaByReflection(customType);
    }

    public override void InitializeContext(IConnectionInfo cxInfo, object context, QueryExecutionManager executionManager)
    {
      _connectionInfo = cxInfo;
      _howToDisplayInGrid = ConnectionDialog.GetHowToDisplayInGrid(cxInfo) ?? DefaultDisplayInGrid;
      if (OperatingSystem.IsWindows())
        LLBLWinformHelper.ForceInitialization();
      _membersToExclude = ConnectionDialog.GetMembersToExclude(cxInfo).ToList();
      ConfigureLLBLGen(cxInfo);
      var daoBaseType = EntityHelper.GetDaoBaseImplementation(context.GetType().BaseType.Assembly);
      if (daoBaseType == null)
        InitializeAdapter(cxInfo, context, executionManager);
      else
        InitializeSelfservicing(cxInfo, daoBaseType, executionManager);
    }

    public override void TearDownContext(IConnectionInfo cxInfo, object context, QueryExecutionManager executionManager, object[] constructorArguments)
    {
      base.TearDownContext(cxInfo, context, executionManager, constructorArguments);
      DisposeAdapter(context);
    }

    private static void ConfigureLLBLGen(IConnectionInfo cxInfo)
    {
      var dqePath = new[] {cxInfo.CustomTypeInfo.CustomAssemblyPath}.Concat(ConnectionDialog.GetAdapterAssemblies(cxInfo))
        .Select(path => Path.Combine(Path.GetDirectoryName(path), SqlServerDQE)).FirstOrDefault(File.Exists);
      // Without a path LINQPad can still find it in the NuGet cache, if the model has a deps.json file
      var sqlServerDQE = LoadAssemblySafely(dqePath ?? SqlServerDQE)
                         ?? throw new FileNotFoundException($"{SqlServerDQE} is not in the folder of the model or the adapter. The driver only supports SQL Server.", SqlServerDQE);
      LLBLGenConfigurator.Configure(LLBLGenSettings.Load(cxInfo.AppConfigPath), sqlServerDQE);
    }
  }
}
