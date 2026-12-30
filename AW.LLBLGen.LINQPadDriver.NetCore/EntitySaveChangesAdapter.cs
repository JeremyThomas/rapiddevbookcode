using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using LINQPad.Extensibility.DataContext;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.LLBLGen.DataContextDriver
{
  /// <summary>
  ///   Saves what the user changes in LINQPad's grid. LINQPad sets the properties of the entity first, and shows the message of an exception.
  /// </summary>
  internal class EntitySaveChangesAdapter : SaveChangesAdapter
  {
    private readonly Type _entityType;
    private readonly Func<IDataAccessAdapter> _createDataAccessAdapter;
    private readonly IReadOnlyList<KeyValuePair<string, int?>> _editableMembers;

    private EntitySaveChangesAdapter(Type entityType, Func<IDataAccessAdapter> createDataAccessAdapter)
    {
      _entityType = entityType;
      _createDataAccessAdapter = createDataAccessAdapter;
      _editableMembers = FindEditableMembers(entityType).ToList();
    }

    /// <param name="elementType">The type of the rows.</param>
    /// <param name="createDataAccessAdapter">
    ///   Makes an adapter for each save, as the grid is still there when the query has ended and its adapter is disposed. Not used for SelfServicing.
    /// </param>
    /// <returns>Null if the rows can't be edited.</returns>
    public static SaveChangesAdapter Create(Type elementType, Func<IDataAccessAdapter> createDataAccessAdapter)
    {
      var canSave = typeof (IEntityCore).IsAssignableFrom(elementType) && !elementType.IsAbstract && elementType.GetConstructor(Type.EmptyTypes) != null;
      return canSave ? new EntitySaveChangesAdapter(elementType, createDataAccessAdapter) : null;
    }

    private static IEnumerable<KeyValuePair<string, int?>> FindEditableMembers(Type entityType)
    {
      var fields = ((IEntityCore) Activator.CreateInstance(entityType)).Fields;
      // A subtype has the key fields of its supertype too, with the same name
      var fieldsByName = Enumerable.Range(0, fields.Count).Select(i => fields[i]).ToLookup(f => f.Name);
      foreach (var property in entityType.GetProperties().Where(p => p.GetSetMethod() != null && fieldsByName.Contains(p.Name)))
      {
        var fieldsOfProperty = fieldsByName[property.Name].ToList();
        if (fieldsOfProperty.Any(f => f.IsReadOnly))
          continue;
        var maxLength = property.PropertyType == typeof (string) ? fieldsOfProperty.Min(f => f.MaxLength) : 0;
        yield return new KeyValuePair<string, int?>(property.Name, maxLength > 0 && maxLength < int.MaxValue ? maxLength : (int?) null);
      }
    }

    public override string[] GetEditableMembers()
    {
      return _editableMembers.Select(m => m.Key).ToArray();
    }

    public override int?[] GetEditableMemberMaxInputLengths()
    {
      return _editableMembers.Select(m => m.Value).ToArray();
    }

    public override bool StartEditSession(object owningControl)
    {
      return true;
    }

    public override void SaveEditedRow(object row)
    {
      Save(row);
    }

    public override void SaveNewRow(object originalCollection, object row)
    {
      Save(row);
    }

    private void Save(object row)
    {
      bool saved;
      try
      {
        if (row is IEntity entity)
          saved = entity.Save();
        else
          using (var adapter = _createDataAccessAdapter())
            // Refetches, as LINQPad reads the entity again. A SelfServicing entity does that itself
            saved = adapter.SaveEntity((IEntity2) row, true, false);
      }
      catch (ORMConcurrencyException)
      {
        // Its message doesn't say what happened
        saved = false;
      }
      if (!saved)
        throw new InvalidOperationException("The row wasn't saved. It may no longer be in the database, or the database gave it a key that the model doesn't know. Run the query again.");
    }

    /// <summary>
    ///   Deletes all rows or none, as LINQPad leaves them all in the grid if there is an exception.
    /// </summary>
    public override void DeleteRows<T>(T[] rows)
    {
      if (typeof (IEntity).IsAssignableFrom(_entityType))
        DeleteSelfServicing(rows.Cast<IEntity>());
      else
        DeleteAdapter(rows.Cast<IEntity2>());
    }

    private void DeleteSelfServicing(IEnumerable<IEntity> entities)
    {
      using (var transaction = CreateSelfServicingTransaction())
        try
        {
          foreach (var entity in entities)
          {
            transaction.Add((ITransactionalElement) entity);
            CheckDeleted(entity.Delete());
          }
          transaction.Commit();
        }
        catch
        {
          transaction.Rollback();
          throw;
        }
    }

    /// <summary>
    ///   The class is generated, so it is in the model.
    /// </summary>
    private TransactionBase CreateSelfServicingTransaction()
    {
      var transactionType = _entityType.Assembly.GetExportedTypes().First(t => typeof (TransactionBase).IsAssignableFrom(t) && !t.IsAbstract);
      return (TransactionBase) Activator.CreateInstance(transactionType, IsolationLevel.ReadCommitted, "LINQPad");
    }

    private void DeleteAdapter(IEnumerable<IEntity2> entities)
    {
      using (var adapter = _createDataAccessAdapter())
      {
        adapter.StartTransaction(IsolationLevel.ReadCommitted, "LINQPad");
        try
        {
          foreach (var entity in entities)
            CheckDeleted(adapter.DeleteEntity(entity));
          adapter.Commit();
        }
        catch
        {
          adapter.Rollback();
          throw;
        }
      }
    }

    private static void CheckDeleted(bool deleted)
    {
      if (!deleted)
        throw new InvalidOperationException("Nothing was deleted, as a row is no longer in the database.");
    }
  }
}
