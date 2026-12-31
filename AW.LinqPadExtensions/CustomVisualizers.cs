using System;
using System.Collections;
using System.Collections.Generic;
#if NETFRAMEWORK
using System.Data.Linq;
#endif
using System.Linq.Expressions;
using System.Reflection;
using System.Windows.Forms;
using AW.Helper;
using AW.Winforms.Helpers.Controls;
using AW.Winforms.Helpers.EntityViewer;
using LINQPad.Extensibility.DataContext;

namespace LINQPad
{
  public static class CustomVisualizers
  {
    #region DataGridView

    /// <summary>
    ///   10
    /// </summary>
    public const ushort DefaultPageSize = 10;

    /// <summary>
    ///   Displays the enumerable in a paged DataGridView Custom Visualizer.
    /// </summary>
    /// <param name="enumerable"> The enumerable. </param>
    /// <returns> </returns>
// ReSharper disable UnusedMember.Global
    public static object DisplayInGrid(this IEnumerable enumerable)
    {
      return DisplayInGrid(enumerable, DefaultPageSize);
    }

    /// <summary>
    ///   Displays the enumerable in a paged DataGridView Custom Visualizer.
    /// </summary>
    /// <param name="enumerable"> The enumerable. </param>
    /// <param name="pageSize"> Size of the page. </param>
    /// <returns> </returns>
// ReSharper disable MemberCanBePrivate.Global
    public static IEnumerable DisplayInGrid(this IEnumerable enumerable, ushort pageSize)
    {
      return DisplayInGrid(enumerable, (IDataEditorPersister)null, pageSize);
    }

    // ReSharper disable PossibleMultipleEnumeration

    /// <summary>
    ///   Displays the enumerable in a paged DataGridView Custom Visualizer.
    /// </summary>
    /// <param name="enumerable">The enumerable.</param>
    /// <param name="dataEditorPersister">The data editor persister.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="options">The options.</param>
    /// <returns>Null so can be used in a linqpad expression</returns>
    public static IEnumerable DisplayInGrid(this IEnumerable enumerable, IDataEditorPersister dataEditorPersister, ushort pageSize = DefaultPageSize, GridOptions options = null)
    {
      if (enumerable != null)
      {
        ShowInPanel(enumerable, new GridDataEditor(enumerable, false, DataEditorPersisterFactory.Create(enumerable, dataEditorPersister), pageSize,
          false, true, options == null ? null : options.MembersToExclude), GetPanelTitle(enumerable, options));
      }
      return null; //So can be used in a linqpad expression
    }

    #endregion

#if NETFRAMEWORK
    #region LinqtoSQL

    public static IEnumerable DisplayInGrid<T>(this Table<T> table, ushort pageSize = DefaultPageSize) where T : class
    {
      return DisplayInGrid(table, table.Context, pageSize);
    }

    /// <summary>
    ///   Edits the DataQuery in a DataGridView.
    /// </summary>
    /// <param name="dataQuery"> The data query (System.Data.Linq.DataQuery`1). </param>
    /// <param name="dataContext"> The data context. </param>
    /// <param name="pageSize"> Size of the page. </param>
    /// <returns> </returns>
    public static IEnumerable DisplayInGrid(this IEnumerable dataQuery, DataContext dataContext, ushort pageSize = DefaultPageSize)
    {
      return DisplayInGrid(dataQuery, new DataEditorLinqtoSQLPersister(dataContext), pageSize);
    }

    // ReSharper restore MemberCanBePrivate.Global

    #endregion
#endif

    #region HierarchyEditor

    #region  ByID

    public static IEnumerable DisplayHierarchyInTree(this IEnumerable enumerable, string iDPropertyName, string parentIDPropertyName, string nameColumn,
      IDataEditorPersister dataEditorPersister = null, params string[] membersToExclude)
    {
      return DisplayControl(enumerable, new HierarchyEditor(enumerable, iDPropertyName, parentIDPropertyName, nameColumn, DataEditorPersisterFactory.Create(enumerable, dataEditorPersister), membersToExclude));
    }

    public static IEnumerable<T> DisplayHierarchyInTree<T, TId, TParentId, TName>(this IEnumerable<T> enumerable, Expression<Func<T, TId>> iDPropertyExpression,
      Expression<Func<T, TParentId>> parentIDPropertyExpression,
      Expression<Func<T, TName>> namePropertyExpression, IDataEditorPersister dataEditorPersister = null, params string[] membersToExclude)
    {
      return DisplayControl(enumerable, HierarchyEditor.HierarchyEditorFactory(enumerable, iDPropertyExpression, parentIDPropertyExpression, namePropertyExpression,
        DataEditorPersisterFactory.Create(enumerable, dataEditorPersister), membersToExclude));
    }

    #endregion

    public static IEnumerable DisplayHierarchyInTree(this IEnumerable enumerable, string nameColumn, string childCollectionPropertyName,
      IDataEditorPersister dataEditorPersister = null, params string[] membersToExclude)
    {
      return DisplayControl(enumerable, new HierarchyEditor(enumerable, nameColumn, childCollectionPropertyName, DataEditorPersisterFactory.Create(enumerable, dataEditorPersister), membersToExclude));
    }

    public static IEnumerable<T> DisplayHierarchyInTree<T, TName, TChildCollection>(this IEnumerable<T> enumerable, Expression<Func<T, TName>> namePropertyExpression,
      Expression<Func<T, TChildCollection>> childCollectionPropertyExpression, IDataEditorPersister dataEditorPersister = null, params string[] membersToExclude)
    {
      return DisplayControl(enumerable, HierarchyEditor.HierarchyEditorFactory(enumerable, namePropertyExpression, childCollectionPropertyExpression,
        DataEditorPersisterFactory.Create(enumerable, dataEditorPersister), membersToExclude));
    }

    public static IEnumerable<T> DisplayHierarchyInTree<T, TI, TName, TChildCollection>(this IEnumerable<T> enumerable, Func<T, TI> iDFunc, Func<T, bool> isChildFunc,
      Func<T, TI> parentIDFunc, Action<T, T> assignToParentFunc,
      Expression<Func<T, TName>> namePropertyExpression,
      Expression<Func<T, TChildCollection>> childCollectionPropertyExpression, IDataEditorPersister dataEditorPersister = null, params string[] membersToExclude)
    {
      return DisplayControl(enumerable, HierarchyEditor.HierarchyEditorFactory(enumerable, iDFunc, isChildFunc, parentIDFunc, assignToParentFunc,
        namePropertyExpression, childCollectionPropertyExpression, DataEditorPersisterFactory.Create(enumerable, dataEditorPersister)));
    }

    #endregion

    public static T DisplayControl<T>(T o, Control control)
    {
      if (o != null)
        ShowInPanel(o, control, GetPanelTitle(o));
      return default(T); //So can be used in a linqpad expression ala LINQPad.Extensions.Dump
    }

    /// <summary>
    ///   Shows the control in an output panel of its own.
    /// </summary>
    /// <param name="o">Is written instead, if LINQPad has no window.</param>
    /// <param name="control">The control.</param>
    /// <param name="panelTitle">The title, which is shortened for the tab.</param>
    public static void ShowInPanel(object o, Control control, string panelTitle)
    {
#if NETFRAMEWORK
      var outputPanel = PanelManager.DisplayControl(control, TrimTitle(panelTitle));
      outputPanel.ToolTip = panelTitle;
#else
      // LPRun has no window, and would write the properties of the control
      if (Util.HostWindowHandle == IntPtr.Zero)
      {
        o.Dump();
        return;
      }
      // LINQPad.Reference doesn't have PanelManager. Dump gives a control its own panel too, but not when LINQPad's
      // grid button is on: it then shows the properties of the control in a grid
      var displayControl = Type.GetType("LINQPad.PanelManager, LINQPad.Runtime.UI")?.GetMethod("DisplayControl", new[] {typeof (Control), typeof (string)});
      if (displayControl == null)
        control.Dump(TrimTitle(panelTitle));
      else
        displayControl.Invoke(null, new object[] {control, TrimTitle(panelTitle)});
#endif
    }

    private static T DisplayForm<T>(T o, Form form)
    {
      if (o != null)
      {
        form.TopLevel = false;
        form.FormBorderStyle = FormBorderStyle.None;
#if NETFRAMEWORK
        DisplayControl(o, form);
#else
        // Dump shows a form as a window
        form.Dock = DockStyle.Fill;
        var panel = new Panel();
        panel.Controls.Add(form);
        form.Show();
        DisplayControl(o, panel);
#endif
      }
      return o; //So can be used in a linqpad expression
    }

    private static string GetPanelTitle(object o, GridOptions options = null)
    {
      return options == null || options.PanelTitle == null ? GetFriendlyObjectTypeName(o) : options.PanelTitle;
    }

    private static string TrimTitle(string panelTitle, int trimLength = 25)
    {
      if (panelTitle.Length > trimLength)
        panelTitle = panelTitle.Substring(0, trimLength - 5) + "...";
      return panelTitle;
    }

#if NETFRAMEWORK
    private static MethodInfo _objectToStringMethodInfo;

    private static string GetFriendlyObjectTypeName(object o)
    {
      if (_objectToStringMethodInfo == null)
      {
        var explorerGridType = typeof (PanelManager).Assembly.GetType("LINQPad.UI.ExplorerGrid");
        if (explorerGridType != null)
          _objectToStringMethodInfo = explorerGridType.GetMethod("ObjectToString", BindingFlags.Public | BindingFlags.Static);
      }
      return _objectToStringMethodInfo == null ? o.GetType().FriendlyName() :
        Convert.ToString(_objectToStringMethodInfo.Invoke(null, BindingFlags.InvokeMethod, null, new[] {o}, null));
    }
#else
    private static string GetFriendlyObjectTypeName(object o)
    {
      return MetaDataHelper.GetObjectTypeOrEnumerableItemType(o).FriendlyName();
    }
#endif

    /// <summary>
    ///   Browse the properties of an object and any objects it references in the LINQPad output panel.
    /// </summary>
    /// <remarks>https://github.com/JeremyThomas/rapiddevbookcode/wiki/ObjectInspector</remarks>
    /// <param name="objectToBrowse">The object to browse.</param>
    /// <returns>The object to browse.</returns>
    public static object Inspect(this object objectToBrowse)
    {
      return DisplayForm(objectToBrowse, new FrmEntityViewer(objectToBrowse));
    }

    // ReSharper restore PossibleMultipleEnumeration
    // ReSharper restore UnusedMember.Global
  }
}