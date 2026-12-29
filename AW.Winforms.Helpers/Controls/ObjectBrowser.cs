using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using AW.Helper;

namespace AW.Winforms.Helpers.Controls
{
  /// <summary>
  ///   A tree of the fields and properties of an object, and of the items if it is a collection.
  /// </summary>
  /// <remarks>
  ///   Replaces the State Browser control (sliver.Windows.Forms.StateBrowser.dll, by Jeff Key, 2003), which came without source or
  ///   a licence. Written from scratch to behave much the same.
  ///   The values of a node are only read when it is expanded, as reading a property can be slow, e.g. with lazy loading.
  ///   For the same reason a sequence that isn't a collection is not enumerated.
  /// </remarks>
  public class ObjectBrowser : TreeView
  {
    private readonly ContextMenuStrip _contextMenu = new ContextMenuStrip();
    private object _objectToBrowse;
    private bool _showDataTypes = true;
    private bool _showNonPublicMembers;
    private bool _showStaticMembers;

    public ObjectBrowser()
    {
      HideSelection = false;
      _contextMenu.Items.Add("Refresh", null, (sender, e) => RefreshObject());
      ContextMenuStrip = _contextMenu;
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object ObjectToBrowse
    {
      get { return _objectToBrowse; }
      set
      {
        _objectToBrowse = value;
        RefreshObject();
      }
    }

    [DefaultValue(true)]
    public bool ShowDataTypes
    {
      get { return _showDataTypes; }
      set { SetOption(ref _showDataTypes, value); }
    }

    [DefaultValue(false)]
    public bool ShowNonPublicMembers
    {
      get { return _showNonPublicMembers; }
      set { SetOption(ref _showNonPublicMembers, value); }
    }

    [DefaultValue(false)]
    public bool ShowStaticMembers
    {
      get { return _showStaticMembers; }
      set { SetOption(ref _showStaticMembers, value); }
    }

    /// <summary>
    ///   The value of the selected node. Null if there is no selection or the value could not be read.
    /// </summary>
    [Browsable(false)]
    public object SelectedValue
    {
      get { return SelectedNode is ValueNode node ? node.Value : null; }
    }

    /// <summary>
    ///   Reads the object again.
    /// </summary>
    public void RefreshObject()
    {
      BeginUpdate();
      try
      {
        Nodes.Clear();
        if (_objectToBrowse == null)
          return;
        var root = new ValueNode("[" + GetTypeName(_objectToBrowse.GetType()) + "]", _objectToBrowse);
        Nodes.Add(root);
        AddChildren(root);
        root.Expand();
      }
      finally
      {
        EndUpdate();
      }
    }

    protected override void OnBeforeExpand(TreeViewCancelEventArgs e)
    {
      if (e.Node is ValueNode node && !node.ChildrenAdded)
      {
        BeginUpdate();
        try
        {
          AddChildren(node);
        }
        finally
        {
          EndUpdate();
        }
      }
      base.OnBeforeExpand(e);
    }

    protected override void Dispose(bool disposing)
    {
      if (disposing)
        _contextMenu.Dispose();
      base.Dispose(disposing);
    }

    private void SetOption(ref bool option, bool value)
    {
      if (option == value)
        return;
      option = value;
      RefreshObject();
    }

    private void AddChildren(ValueNode node)
    {
      node.ChildrenAdded = true;
      node.Nodes.Clear();
      var children = new List<TreeNode>();
      try
      {
        // One by one, so that the nodes before a failure are kept
        foreach (var child in node.Value is ICollection collection ? CreateItemNodes(collection) : CreateMemberNodes(node.Value))
          children.Add(child);
      }
      catch (Exception e)
      {
        children.Add(CreateFailedNode("", null, e));
      }
      node.Nodes.AddRange(children.ToArray());
    }

    private IEnumerable<TreeNode> CreateItemNodes(ICollection collection)
    {
      if (collection is IDictionary dictionary)
      {
        // Not foreach, which gives key value pairs or dictionary entries depending on the type of dictionary
        var entries = dictionary.GetEnumerator();
        while (entries.MoveNext())
          yield return CreateValueNode(FormatSimpleValue(entries.Key), entries.Value, null);
      }
      else
      {
        var index = 0;
        foreach (var item in collection)
          yield return CreateValueNode(index++.ToString(), item, null);
      }
    }

    private IEnumerable<TreeNode> CreateMemberNodes(object value)
    {
      var bindingFlags = BindingFlags.Public | BindingFlags.Instance;
      if (ShowNonPublicMembers)
        bindingFlags |= BindingFlags.NonPublic;
      if (ShowStaticMembers)
        bindingFlags |= BindingFlags.Static | BindingFlags.FlattenHierarchy;
      return value.GetType().GetMembers(bindingFlags).Where(IsReadable).OrderBy(member => member.Name, StringComparer.OrdinalIgnoreCase)
        .Select(member => CreateMemberNode(member, value));
    }

    private bool IsReadable(MemberInfo member)
    {
      if (member is PropertyInfo property)
        return property.GetGetMethod(ShowNonPublicMembers) != null && property.GetIndexParameters().Length == 0;
      // The compiler's fields only repeat the automatic properties
      return member is FieldInfo && !member.IsDefined(typeof (CompilerGeneratedAttribute), false);
    }

    private TreeNode CreateMemberNode(MemberInfo member, object owner)
    {
      var property = member as PropertyInfo;
      var field = member as FieldInfo;
      var declaredType = property == null ? field.FieldType : property.PropertyType;
      try
      {
        return CreateValueNode(member.Name, property == null ? field.GetValue(owner) : property.GetValue(owner), declaredType);
      }
      catch (Exception e)
      {
        return CreateFailedNode(member.Name, declaredType, e);
      }
    }

    private TreeNode CreateValueNode(string name, object value, Type declaredType)
    {
      var text = name + FormatType(value == null ? declaredType : value.GetType());
      if (value == null)
        return new ValueNode(text + " (null)", null);
      if (IsSimple(value))
        return new ValueNode(text + " = " + FormatSimpleValue(value), value);

      var hasChildren = true;
      if (value is ICollection collection)
      {
        var count = collection.Count;
        text += count == 1 ? " (1 item)" : " (" + count + " items)";
        hasChildren = count > 0;
      }
      var node = new ValueNode(text, value);
      if (hasChildren)
      {
        // Gives the node its expand button
        node.Nodes.Add("");
        node.ChildrenAdded = false;
      }
      return node;
    }

    private TreeNode CreateFailedNode(string name, Type declaredType, Exception exception)
    {
      var cause = exception is TargetInvocationException && exception.InnerException != null ? exception.InnerException : exception;
      return new ValueNode((name + FormatType(declaredType) + " <" + cause.GetType().Name + ": " + cause.Message + ">").TrimStart(), null);
    }

    private string FormatType(Type type)
    {
      return ShowDataTypes && type != null ? " [" + GetTypeName(type) + "]" : "";
    }

    private static string GetTypeName(Type type)
    {
      return type.FriendlyName(false, showDeclaringType: false);
    }

    /// <summary>
    ///   Strings, numbers, dates, enums, GUIDs and the like, whose text says all there is to know.
    /// </summary>
    private static bool IsSimple(object value)
    {
      return value is IConvertible || value is IFormattable;
    }

    private static string FormatSimpleValue(object value)
    {
      return value is string ? "\"" + value + "\"" : value.ToString();
    }

    private class ValueNode : TreeNode
    {
      public ValueNode(string text, object value) : base(text)
      {
        Value = value;
        ChildrenAdded = true;
      }

      public object Value { get; }

      public bool ChildrenAdded { get; set; }
    }
  }
}
