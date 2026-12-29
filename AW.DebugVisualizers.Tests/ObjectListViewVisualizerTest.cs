using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using JesseJohnston;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using View = JesseJohnston.ObjectListView;

namespace AW.DebugVisualizers.Tests
{
  [TestClass, TestCategory("No database")]
  public class ObjectListViewVisualizerTest
  {
    /// <summary>
    ///   Deliberately not serializable, which the visualizer used to require
    /// </summary>
    public class Item
    {
      public event EventHandler NameChanged { add { } remove { } }

      public string Name { get; set; }
      public int? Size { get; set; }
      public DayOfWeek Day { get; set; }
      public Version Version { get; set; }
      public string Broken { get { throw new InvalidOperationException(); } }
    }

    private static List<Item> CreateItems()
    {
      return new List<Item>
      {
        new Item {Name = "b", Size = 2, Day = DayOfWeek.Friday, Version = new Version(1, 2)},
        new Item {Name = "a", Size = 3},
        new Item {Name = "c"}
      };
    }

    private static IEnumerable<IBindingListView> CreateViews()
    {
      yield return new View(CreateItems()) {Sort = "Name DESC", Filter = "Size > 1"};
      yield return new ObjectListView<Item>(CreateItems()) {Sort = "Name DESC", Filter = "Size > 1"};
    }

    private static DataSet Send(object view)
    {
      using (var stream = new MemoryStream())
      {
        new ObjectListViewVisualizerObjectSource().GetData(view, stream);
        stream.Position = 0;
        var dataSet = new DataSet();
        dataSet.ReadXml(stream, XmlReadMode.ReadSchema);
        return dataSet;
      }
    }

    [TestMethod]
    public void SendsTheViewAndTheList()
    {
      foreach (var view in CreateViews())
      {
        var dataSet = Send(view);
        CollectionAssert.AreEqual(new[] {"b", "a"}, dataSet.Tables["View"].Rows.Cast<DataRow>().Select(r => r["Name"]).ToArray(), view.GetType().Name);
        var list = dataSet.Tables["List"];
        CollectionAssert.AreEqual(new[] {"b", "a", "c"}, list.Rows.Cast<DataRow>().Select(r => r["Name"]).ToArray());
        CollectionAssert.AreEqual(new[] {"Broken", "Day", "Name", "Size", "Version"}, list.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToArray());
        CollectionAssert.AreEqual(new object[] {DBNull.Value, "Friday", "b", 2, "1.2"}, list.Rows[0].ItemArray);
        Assert.AreEqual(DBNull.Value, list.Rows[2]["Size"]);
      }
    }

    [TestCategory("Winforms"), TestMethod]
    public void FormShowsTheFacts()
    {
      foreach (var view in CreateViews())
        using (var form = ObjectListViewHelper.CreateVisualizerForm(view))
        {
          form.Show();
          Func<string, string> text = name => form.Controls.Find(name, true).Single().Text;
          Assert.AreEqual("Item", text("labelListItemType"));
          Assert.AreEqual("List<Item>", text("labelListType"));
          Assert.AreEqual("Size > 1", text("textBoxFilter"));
          Assert.AreEqual("Yes", text("labelPropertyChangedEvents"));
          Assert.AreEqual("No", text("labelINotifyPropertyChanged"));
          Assert.AreEqual("No", text("labelIEditableObject"));
          var sort = ((ListView) form.Controls.Find("listViewSort", true).Single()).Items.Cast<ListViewItem>().Single();
          Assert.AreEqual("Name", sort.Text);
          Assert.AreEqual("Descending", sort.SubItems[1].Text);
          foreach (var gridName in new[] {"dataGridView", "dataGridList"})
          {
            var grid = (DataGrid) form.Controls.Find(gridName, true).Single();
            Assert.AreEqual(5, grid.TableStyles[0].GridColumnStyles.Count, gridName);
            Assert.AreEqual(((DataView) grid.DataSource).Table.TableName, grid.TableStyles[0].MappingName, gridName);
          }
        }
    }

    [TestMethod]
    public void EmptyViewsAndOtherObjects()
    {
      Assert.AreEqual(0, Send(new ObjectListView<Item>(new List<Item>())).Tables["View"].Rows.Count);
      Assert.AreEqual(0, Send(new View(new List<Item>())).Tables["List"].Rows.Count);
      Assert.IsNull(ObjectListViewHelper.CreateVisualizerForm(new List<Item>()));
    }

    [TestCategory("Winforms"), TestMethod, Timeout(60000)]
    public void ShowInVisualizerDevelopmentHostTest()
    {
      foreach (var view in CreateViews())
        VisualizerHost.AssertShows(view, typeof (ObjectListViewVisualizer), typeof (ObjectListViewVisualizerObjectSource), "ObjectListView Visualizer");
    }
  }
}
