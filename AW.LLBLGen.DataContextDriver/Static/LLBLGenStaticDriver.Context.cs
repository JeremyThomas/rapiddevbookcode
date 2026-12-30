using System;
using System.IO;
using System.Reflection;
using AW.Helper;
using AW.Helper.LLBL;
using LINQPad.Extensibility.DataContext;
using SD.LLBLGen.Pro.LinqSupportClasses;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.LLBLGen.DataContextDriver.Static
{
  /// <summary>
  ///   Prepares the model for a query. In a file of its own, as the LINQPad 8 and 9 driver compiles it too.
  /// </summary>
  public partial class LLBLGenStaticDriver
  {
    private void SetSQLTranslationWriter(Type typeBeingTraced, QueryExecutionManager executionManager)
    {
      SetSQLTranslationWriter(typeBeingTraced, null, executionManager);
    }

    private void SetSQLTranslationWriter(DataAccessAdapterBase adapter, QueryExecutionManager executionManager)
    {
      SetSQLTranslationWriter(adapter.GetType(), adapter, executionManager);
    }

    private void SetSQLTranslationWriter(Type typeBeingTraced, object objectBeingTraced, QueryExecutionManager executionManager)
    {
      if (executionManager != null)
      {
        var eventInfo = typeBeingTraced.GetEvent(SQLTraceEventArgs.SqlTraceEventName);
        if (eventInfo == null)
          ORMQueryExecutionListener.AddORMQueryExecutionListener(executionManager);
        else
          try
          {
            SubscribeToSqlTraceEvent(objectBeingTraced, eventInfo, executionManager.SqlTranslationWriter);
          }
          catch (Exception e)
          {
            e.LogException();
          }
      }
    }

    public void SubscribeToSqlTraceEvent(object objectBeingTraced, EventInfo eventInfo, TextWriter sqlTranslationWriter)
    {
      _sqlTranslationWriter = sqlTranslationWriter;
      //EventHandler<EventArgs> handler = (sender, e) => SQLTraceEventArgs.WriteSQLTranslation(_sqlTranslationWriter, e);
      //var handler = new Action<object, EventArgs>((sender, e) => SQLTraceEventArgs.WriteSQLTranslation(_sqlTranslationWriter, e));
      //var typedDelegate = Delegate.CreateDelegate(eventInfo.EventHandlerType, _sqlTranslationWriter, handler.Method);

      var typedDelegate = Delegate.CreateDelegate(eventInfo.EventHandlerType, this, HandlerSQLTraceEvent);
      eventInfo.AddEventHandler(objectBeingTraced, typedDelegate);
    }

    private static readonly MethodInfo HandlerSQLTraceEvent = MetaDataHelper.GetMethodInfo<LLBLGenStaticDriver>(x => x.SQLTraceEventHandler(null, null));

    private TextWriter _sqlTranslationWriter;

    private void SQLTraceEventHandler(object sender, EventArgs e)
    {
      SQLTraceEventArgs.WriteSQLTranslation(_sqlTranslationWriter, e);
    }

    private void InitializeSelfservicing(IConnectionInfo cxInfo, Type commonDaoBaseType, QueryExecutionManager executionManager)
    {
      EntityHelper.SetSelfservicingConnectionString(commonDaoBaseType, cxInfo.DatabaseInfo.CustomCxString);
      SetSQLTranslationWriter(commonDaoBaseType, executionManager);
    }

    /// <summary>
    ///   Initializes the adapter.
    /// </summary>
    /// <remarks></remarks>
    /// <param name="cxInfo">The cx information.</param>
    /// <param name="context">The context.</param>
    /// <param name="executionManager">The execution manager.</param>
    private void InitializeAdapter(IConnectionInfo cxInfo, object context, QueryExecutionManager executionManager)
    {
      var linqMetaData = context as ILinqMetaData;
      if (linqMetaData == null && !(context is IElementCreatorCore))
      {
        var type = context.GetType();
        type = type.BaseType ?? type;
        GeneralHelper.TraceOut(type.AssemblyQualifiedName + Environment.NewLine + "is not a" + Environment.NewLine + typeof (ILinqMetaData).AssemblyQualifiedName);
      }
      else
      {
        var adapter = LLBLGenDriverHelper.GetAdapter(cxInfo);
        if (adapter != null)
        {
          if (linqMetaData == null)
            LLBLGenDriverHelper.MostRecentAdapter = adapter;
          else
          {
            dynamic linqMetaDataDynamic = linqMetaData;
            linqMetaDataDynamic.AdapterToUse = adapter;
            var functionMappingStoreMember = ConnectionDialog.GetDriverDataValue(cxInfo, ConnectionDialog.FunctionMappingStoreMember);
            if (!string.IsNullOrWhiteSpace(functionMappingStoreMember))
            {
              var adapterType = adapter.GetType();
              var propinfo = adapterType.GetProperty(functionMappingStoreMember, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
              // Leave (FunctionMappingStore) cast in place, despite what resharper suggests
              // ReSharper disable RedundantCast
              if (propinfo != null)
                linqMetaDataDynamic.CustomFunctionMappings = (FunctionMappingStore) propinfo.GetValue(adapter, null);
              var methodInfo = adapterType.GetMethod(functionMappingStoreMember);
              if (methodInfo != null)
                linqMetaDataDynamic.CustomFunctionMappings = (FunctionMappingStore) methodInfo.Invoke(adapter, BindingFlags.InvokeMethod, null, null, null);
              var fieldInfo = adapterType.GetField(functionMappingStoreMember, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
              if (fieldInfo != null)
                linqMetaDataDynamic.CustomFunctionMappings = (FunctionMappingStore) fieldInfo.GetValue(adapter);
              // ReSharper restore RedundantCast
            }
          }
          SetSQLTranslationWriter(adapter, executionManager);
        }
      }
    }

    private static void DisposeAdapter(object context)
    {
      var dataAccessAdapterBase = LLBLGenDriverHelper.GetAdapter(context);
      if (dataAccessAdapterBase == null) return;
      dataAccessAdapterBase.Dispose();
      LLBLGenDriverHelper.MostRecentAdapter = null;
    }
  }
}