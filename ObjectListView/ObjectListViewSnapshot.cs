using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Linq;

namespace JesseJohnston
{
  /// <summary>
  /// What the visualizer shows of an ObjectListView or ObjectListView&lt;T&gt;. It is a copy that doesn't need the types of the program
  /// being debugged, so that it can be sent to the debugger.
  /// </summary>
  internal sealed class ObjectListViewSnapshot
  {
    private const string ViewTableName = "View";
    private const string ListTableName = "List";
    private const string SortTableName = "Sort";
    private const string FactsTableName = "Facts";

    private readonly DataSet dataSet;

    private ObjectListViewSnapshot(DataSet dataSet)
    {
      this.dataSet = dataSet;
    }

    /// <summary>The items sorted and filtered by the view.</summary>
    public DataTable ViewItems { get { return dataSet.Tables[ViewTableName]; } }

    /// <summary>All the items of the underlying list.</summary>
    public DataTable ListItems { get { return dataSet.Tables[ListTableName]; } }

    /// <summary>Property names and directions.</summary>
    public IEnumerable<string[]> Sorts { get { return dataSet.Tables[SortTableName].Rows.Cast<DataRow>().Select(r => new[] {(string) r[0], (string) r[1]}); } }

    public string ListTypeName { get { return GetFact<string>("ListTypeName"); } }
    public string ListTypeFullName { get { return GetFact<string>("ListTypeFullName"); } }
    public string ItemTypeName { get { return GetFact<string>("ItemTypeName"); } }
    public string ItemTypeFullName { get { return GetFact<string>("ItemTypeFullName"); } }
    public string Filter { get { return GetFact<string>("Filter"); } }
    /// <summary>The names, comma separated, of the item properties that have a changed event.</summary>
    public string NotifyingProperties { get { return GetFact<string>("NotifyingProperties"); } }
    public bool ItemIsEditableObject { get { return GetFact<bool>("ItemIsEditableObject"); } }
    public bool ItemNotifiesPropertyChanged { get { return GetFact<bool>("ItemNotifiesPropertyChanged"); } }
    public bool ListSupportsListChanged { get { return GetFact<bool>("ListSupportsListChanged"); } }
    public bool ListRaisesItemChangedEvents { get { return GetFact<bool>("ListRaisesItemChangedEvents"); } }
    public bool ListIsReadOnly { get { return GetFact<bool>("ListIsReadOnly"); } }
    public bool ListIsFixedSize { get { return GetFact<bool>("ListIsFixedSize"); } }
    public bool ListIsSynchronized { get { return GetFact<bool>("ListIsSynchronized"); } }

    /// <returns>Null if data is not an ObjectListView or an ObjectListView&lt;T&gt;.</returns>
    public static ObjectListViewSnapshot Create(object data)
    {
      var view = data as ObjectListView;
      if (view != null)
        return Create(view, view.List, view.ItemType, view.List.IsReadOnly, view.FilterPredicate != null);

      for (var type = data == null ? null : data.GetType(); type != null; type = type.BaseType)
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof (ObjectListView<>))
        {
          Func<ObjectListView<object>, ObjectListViewSnapshot> createGeneric = CreateGeneric;
          return (ObjectListViewSnapshot) createGeneric.Method.GetGenericMethodDefinition().MakeGenericMethod(type.GetGenericArguments()).Invoke(null, new[] {data});
        }
      return null;
    }

    private static ObjectListViewSnapshot CreateGeneric<T>(ObjectListView<T> view)
    {
      return Create(view, view.List, typeof (T), view.List.IsReadOnly, view.FilterPredicate != null);
    }

    private static ObjectListViewSnapshot Create(IBindingListView view, IEnumerable list, Type itemType, bool isReadOnly, bool hasFilterPredicate)
    {
      var sorts = new DataTable(SortTableName);
      sorts.Columns.Add("Property");
      sorts.Columns.Add("Direction");
      foreach (ListSortDescription sort in view.SortDescriptions)
        sorts.Rows.Add(sort.PropertyDescriptor.Name, sort.SortDirection.ToString());

      var nonGenericList = list as IList;
      var raisesItemChangedEvents = list as IRaiseItemChangedEvents;
      var facts = CreateFacts(new Dictionary<string, object>
      {
        {"ListTypeName", GetDisplayName(list.GetType())},
        {"ListTypeFullName", list.GetType().FullName},
        {"ItemTypeName", itemType == null ? null : itemType.Name},
        {"ItemTypeFullName", itemType == null ? null : itemType.FullName},
        {"Filter", hasFilterPredicate ? "(FilterPredicate is in effect)" : view.Filter},
        {"NotifyingProperties", string.Join(", ", GetPropertiesWithChangedEvent(itemType).ToArray())},
        {"ItemIsEditableObject", typeof (IEditableObject).IsAssignableFrom(itemType)},
        {"ItemNotifiesPropertyChanged", typeof (INotifyPropertyChanged).IsAssignableFrom(itemType)},
        {"ListSupportsListChanged", SupportsListChanged(list)},
        {"ListRaisesItemChangedEvents", raisesItemChangedEvents != null && raisesItemChangedEvents.RaisesItemChangedEvents},
        {"ListIsReadOnly", isReadOnly},
        {"ListIsFixedSize", nonGenericList != null && nonGenericList.IsFixedSize},
        {"ListIsSynchronized", nonGenericList != null && nonGenericList.IsSynchronized}
      });

      var viewProperties = ((ITypedList) view).GetItemProperties(null);
      var listProperties = itemType == null ? PropertyDescriptorCollection.Empty : TypeDescriptor.GetProperties(itemType);
      return new ObjectListViewSnapshot(DataTableTransport.ToTransportable(new[]
      {
        CreateItems(ViewTableName, view, viewProperties), CreateItems(ListTableName, list, listProperties), sorts, facts
      }));
    }

    private static DataTable CreateFacts(Dictionary<string, object> facts)
    {
      var table = new DataTable(FactsTableName);
      foreach (var fact in facts)
        table.Columns.Add(fact.Key, fact.Value is bool ? typeof (bool) : typeof (string));
      table.Rows.Add(facts.Values.ToArray());
      return table;
    }

    private T GetFact<T>(string name)
    {
      var value = dataSet.Tables[FactsTableName].Rows[0][name];
      return value == DBNull.Value ? default(T) : (T) value;
    }

    private static DataTable CreateItems(string name, IEnumerable items, PropertyDescriptorCollection properties)
    {
      var table = new DataTable(name);
      var columnProperties = properties.Cast<PropertyDescriptor>().GroupBy(p => p.Name).Select(g => g.First()).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
      foreach (var property in columnProperties)
        table.Columns.Add(property.Name, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType);
      foreach (var item in items)
        table.Rows.Add(columnProperties.Select(p => GetValue(p, item)).ToArray());
      return table;
    }

    private static object GetValue(PropertyDescriptor property, object item)
    {
      try
      {
        return item == null ? null : property.GetValue(item);
      }
      catch (Exception)
      {
        return null; // One property that can't be read shouldn't stop the rest from being shown
      }
    }

    private static string GetDisplayName(Type type)
    {
      return type.IsGenericType ? type.Name.Replace("`1", "<" + type.GetGenericArguments()[0].Name + ">") : type.Name;
    }

    private static bool SupportsListChanged(IEnumerable list)
    {
      if (list is IBindingList)
        return true;
      var listChanged = list.GetType().GetEvent("ListChanged");
      return listChanged != null && listChanged.EventHandlerType == typeof (ListChangedEventHandler);
    }

    private static IEnumerable<string> GetPropertiesWithChangedEvent(Type itemType)
    {
      return itemType == null
        ? Enumerable.Empty<string>()
        : from property in itemType.GetProperties()
          let changedEvent = itemType.GetEvent(property.Name + "Changed")
          where changedEvent != null && changedEvent.EventHandlerType == typeof (EventHandler)
          select property.Name;
    }

    public void Write(Stream stream)
    {
      DataTableTransport.Write(dataSet, stream);
    }

    /// <returns>Null if the stream is empty, i.e. there was nothing to visualize.</returns>
    public static ObjectListViewSnapshot Read(Stream stream)
    {
      var dataSet = DataTableTransport.ReadDataSet(stream);
      return dataSet == null ? null : new ObjectListViewSnapshot(dataSet);
    }
  }
}
