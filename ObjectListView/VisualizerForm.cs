using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace JesseJohnston
{
  internal partial class VisualizerForm : Form
  {
    private readonly ObjectListViewSnapshot snapshot;

    public VisualizerForm()
    {
      InitializeComponent();
    }

    public VisualizerForm(ObjectListViewSnapshot snapshot)
      : this()
    {
      if (snapshot == null)
        throw new ArgumentNullException("snapshot");
      this.snapshot = snapshot;
      ShowListItemProperties();
      ShowListProperties();
      ShowItems(dataGridView, dataGridViewTableStyle, snapshot.ViewItems);
      ShowItems(dataGridList, dataGridListTableStyle, snapshot.ListItems);
    }

    private void ShowListProperties()
    {
      labelListType.Text = snapshot.ListTypeName;
      toolTip.SetToolTip(labelListType, snapshot.ListTypeFullName);

      if (snapshot.ListSupportsListChanged)
        ShowYes(labelListSupportsListChanged);
      if (snapshot.ListRaisesItemChangedEvents)
        ShowYes(labelListIRaiseItemChangedEvents);

      labelFixedSize.Visible = snapshot.ListIsFixedSize;
      labelSynced.Visible = snapshot.ListIsSynchronized;
      labelReadOnly.Visible = snapshot.ListIsReadOnly;

      foreach (var sort in snapshot.Sorts)
        listViewSort.Items.Add(new ListViewItem(sort));

      textBoxFilter.Text = snapshot.Filter;
    }

    private void ShowListItemProperties()
    {
      if (snapshot.ItemTypeName == null)
        return;
      labelListItemType.Text = snapshot.ItemTypeName;
      toolTip.SetToolTip(labelListItemType, snapshot.ItemTypeFullName);

      if (snapshot.ItemNotifiesPropertyChanged)
        ShowYes(labelINotifyPropertyChanged);

      if (HasNotifyingProperties)
      {
        ShowYes(labelPropertyChangedEvents);
        toolTip.SetToolTip(labelPropertyChangedEvents, snapshot.NotifyingProperties);

        if (!snapshot.ItemNotifiesPropertyChanged)
          labelINotifyPropertyChanged.ForeColor = Color.DarkOrange;
      }
      else if (!snapshot.ItemNotifiesPropertyChanged)
        labelPropertyChangedEvents.ForeColor = Color.Red;

      if (snapshot.ItemIsEditableObject)
        ShowYes(labelIEditableObject);
    }

    private bool HasNotifyingProperties
    {
      get { return !string.IsNullOrEmpty(snapshot.NotifyingProperties); }
    }

    private static void ShowYes(Label label)
    {
      label.Text = "Yes";
      label.ForeColor = Color.Green;
    }

    private static void ShowItems(DataGrid dataGrid, DataGridTableStyle tableStyle, DataTable items)
    {
      tableStyle.MappingName = items.TableName; // Otherwise the DataGrid ignores our table style
      foreach (DataColumn column in items.Columns)
        tableStyle.GridColumnStyles.Add(new DataGridTextBoxColumn {HeaderText = column.ColumnName, MappingName = column.ColumnName, NullText = "", ReadOnly = true});

      items.DefaultView.AllowNew = false;
      dataGrid.DataSource = items.DefaultView;
    }

    private void buttonAnalysis_Click(object sender, EventArgs e)
    {
      using (var dlg = new AnalysisForm(snapshot.ItemTypeName,
                                        snapshot.ListTypeName,
                                        snapshot.ItemIsEditableObject,
                                        snapshot.ItemNotifiesPropertyChanged,
                                        HasNotifyingProperties,
                                        snapshot.ListSupportsListChanged,
                                        snapshot.ListRaisesItemChangedEvents,
                                        snapshot.ListIsReadOnly,
                                        snapshot.ListIsFixedSize,
                                        snapshot.ListIsSynchronized))
        dlg.ShowDialog();
    }
  }
}
