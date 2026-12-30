using System;
using System.Collections;
using System.Data.Linq;

namespace AW.Helper
{
  public class DataEditorLinqtoSQLPersister : IDataEditorPersister
  {
    private readonly DataContext _dataContext;

    public DataEditorLinqtoSQLPersister(DataContext dataContext)
    {
      _dataContext = dataContext;
    }

    public int Save(object dataToSave = null, bool cascadeDeletes = false)
    {
      var changeSet = _dataContext.GetChangeSet();
      _dataContext.SubmitChanges();
      return changeSet.Inserts.Count + changeSet.Updates.Count;
    }

    public int Delete(object dataToDelete, bool cascade = false)
    {
      _dataContext.SubmitChanges();
      return _dataContext.GetChangeSet().Deletes.Count;
    }

    public bool CanSave(Type typeToSave)
    {
      try
      {
        var metaType = _dataContext.Mapping.GetMetaType(typeToSave);
        //_dataContext.GetTable(typeToSave);
        return metaType.Table != null;
      }
      catch (InvalidOperationException)
      {
        return false;
      }
    }

    public bool Undo(object modifiedData)
    {
      _dataContext.DiscardPendingChanges();
      return true;
    }

    public bool IsDirty(object modifiedData)
    {
      var changeSet = _dataContext.GetChangeSet();
      return changeSet.Updates.Count > 0;
    }

    public bool TracksRemoves(IEnumerable enumerable)
    {
      return false;
    }
  }

  /// <summary>
  ///   http://stackoverflow.com/questions/259219/how-can-i-reject-all-changes-in-a-linq-to-sqls-datacontext
  /// </summary>
  internal static class DataContextExtensions
  {
    /// <summary>
    ///   Discard all pending changes of current DataContext.
    ///   All un-submitted changes, including insert/delete/modify will lost.
    /// </summary>
    /// <param name="context"></param>
    public static void DiscardPendingChanges(this DataContext context)
    {
      context.RefreshPendingChanges(RefreshMode.OverwriteCurrentValues);
      var changeSet = context.GetChangeSet();
      //Undo inserts
      foreach (var objToInsert in changeSet.Inserts)
      {
        context.GetTable(objToInsert.GetType()).DeleteOnSubmit(objToInsert);
      }
      //Undo deletes
      foreach (var objToDelete in changeSet.Deletes)
      {
        context.GetTable(objToDelete.GetType()).InsertOnSubmit(objToDelete);
      }
    }

    /// <summary>
    ///   Refreshes all pending Delete/Update entity objects of current DataContext according to the specified mode.
    ///   Nothing will do on Pending Insert entity objects.
    /// </summary>
    /// <param name="context"></param>
    /// <param name="refreshMode">A value that specifies how optimistic concurrency conflicts are handled.</param>
    public static void RefreshPendingChanges(this DataContext context, RefreshMode refreshMode)
    {
      var changeSet = context.GetChangeSet();
      context.Refresh(refreshMode, changeSet.Deletes);
      context.Refresh(refreshMode, changeSet.Updates);
    }
  }
}