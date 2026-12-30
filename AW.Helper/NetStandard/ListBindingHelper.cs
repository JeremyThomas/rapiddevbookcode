#if !NETFRAMEWORK
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;

namespace AW.Helper
{
  /// <summary>
  ///   Does the same as the methods of System.Windows.Forms.ListBindingHelper that MetaDataHelper uses, without Windows Forms.
  /// </summary>
  internal static class ListBindingHelper
  {
    private static readonly Attribute[] BrowsableAttributeList = {BrowsableAttribute.Yes};

    public static object GetList(object list)
    {
      return list is IListSource listSource ? listSource.GetList() : list;
    }

    public static Type GetListItemType(object list)
    {
      if (list is Type listSourceType && typeof (IListSource).IsAssignableFrom(listSourceType))
        list = Activator.CreateInstance(listSourceType);
      list = GetList(list);
      if (list == null)
        return null;

      var listType = list as Type ?? list.GetType();
      if (typeof (Array).IsAssignableFrom(listType))
        return listType.GetElementType();
      var indexer = GetTypedIndexer(listType);
      if (indexer != null)
        return indexer.PropertyType;
      return list is IEnumerable enumerable ? GetFirstItem(enumerable)?.GetType() ?? typeof (object) : listType;
    }

    public static PropertyDescriptorCollection GetListItemProperties(Type type)
    {
      return TypeDescriptor.GetProperties(GetListItemType(type), BrowsableAttributeList);
    }

    private static PropertyInfo GetTypedIndexer(Type type)
    {
      if (!IsList(type))
        return null;
      var indexers = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.GetIndexParameters().Length > 0 && property.PropertyType != typeof (object)).ToList();
      return indexers.FirstOrDefault(property => property.Name == "Item") ?? indexers.LastOrDefault();
    }

    private static bool IsList(Type type)
    {
      return typeof (IList).IsAssignableFrom(type) || typeof (ITypedList).IsAssignableFrom(type) || typeof (IListSource).IsAssignableFrom(type)
             || IsGenericList(type) || type.GetInterfaces().Any(IsGenericList);
    }

    private static bool IsGenericList(Type type)
    {
      return type.IsGenericType && type.GetGenericTypeDefinition() == typeof (IList<>);
    }

    private static object GetFirstItem(IEnumerable enumerable)
    {
      if (enumerable is IList list)
        return list.Count > 0 ? list[0] : null;
      try
      {
        var enumerator = enumerable.GetEnumerator();
        // Throws for an iterator, so its query isn't run
        enumerator.Reset();
        var first = enumerator.MoveNext() ? enumerator.Current : null;
        enumerator.Reset();
        return first;
      }
      catch (NotSupportedException)
      {
        return null;
      }
    }
  }
}
#endif
