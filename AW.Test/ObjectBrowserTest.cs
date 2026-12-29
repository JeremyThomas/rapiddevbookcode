using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using AW.Helper;
using AW.Test.Helpers;
using AW.Winforms.Helpers.Controls;
using AW.Winforms.Helpers.EntityViewer;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Tests
{
  [TestClass, TestCategory("No database")]
  public class ObjectBrowserTest
  {
    private ObjectBrowser _browser;

    [TestInitialize]
    public void CreateBrowser()
    {
      _browser = new ObjectBrowser();
      // Nodes only expand once the control has a window
      Assert.AreNotEqual(IntPtr.Zero, _browser.Handle);
    }

    [TestCleanup]
    public void DisposeBrowser()
    {
      _browser.Dispose();
    }

    [TestMethod]
    public void ShowsPublicFieldsAndPropertiesInNameOrder()
    {
      _browser.ObjectToBrowse = new Sample();

      Assert.AreEqual("[Sample]", Root.Text);
      Assert.IsTrue(Root.IsExpanded);
      AssertChildren(Root,
        "Broken [String] <InvalidOperationException: No value>",
        "Child [SampleChild]",
        "color [ConsoleColor] = Red",
        "Empty [Int32[]] (0 items)",
        "Inherited [Int32] = 7",
        "Lookup [Dictionary<String, Int32>] (1 item)",
        "Missing [String] (null)",
        "Name [String] = \"text\"",
        "Numbers [List<Int32>] (2 items)",
        "Sequence [CountingSequence]");
    }

    [TestMethod]
    public void HidesDataTypes()
    {
      _browser.ObjectToBrowse = new Sample();
      _browser.ShowDataTypes = false;

      var texts = TextsOf(Root.Nodes);
      CollectionAssert.Contains(texts, "Name = \"text\"");
      CollectionAssert.Contains(texts, "Missing (null)");
      CollectionAssert.Contains(texts, "Numbers (2 items)");
      CollectionAssert.Contains(texts, "Child");
    }

    [TestMethod]
    public void ShowsNonPublicAndStaticMembersOnRequest()
    {
      _browser.ObjectToBrowse = new Sample();
      var publicMembers = TextsOf(Root.Nodes);

      _browser.ShowNonPublicMembers = true;
      // Without the compiler's fields for the automatic properties
      CollectionAssert.AreEquivalent(new[] {"_secret [Int32] = 42", "InheritedProtected [Int32] = 8"}, TextsOf(Root.Nodes).Except(publicMembers).ToList());

      _browser.ShowNonPublicMembers = false;
      _browser.ShowStaticMembers = true;
      CollectionAssert.AreEquivalent(new[] {"InheritedShared [Int32] = 10", "Shared [Int32] = 9"}, TextsOf(Root.Nodes).Except(publicMembers).ToList());
    }

    [TestMethod]
    public void ExpandingShowsMembersAndItems()
    {
      _browser.ObjectToBrowse = new Sample();

      AssertChildren(Expand("Child"), "Number [Int32] = 1");
      AssertChildren(Expand("Numbers"), "0 [Int32] = 5", "1 [Int32] = 6");
      AssertChildren(Expand("Lookup"), "\"key\" [Int32] = 3");
      Assert.AreEqual(0, Find("Empty").Nodes.Count);
      Assert.AreEqual(0, Find("Name").Nodes.Count);
    }

    [TestMethod]
    public void ReadsMembersOnlyWhenExpanded()
    {
      var child = new SampleChild();
      _browser.ObjectToBrowse = new Sample {Child = child};
      Assert.AreEqual(0, child.TimesRead);

      var node = Expand("Child");
      node.Collapse();
      node.Expand();
      Assert.AreEqual(1, child.TimesRead);
    }

    [TestMethod]
    public void DoesNotEnumerateSequences()
    {
      var sample = new Sample();
      _browser.ObjectToBrowse = sample;

      AssertChildren(Expand("Sequence"), "TimesEnumerated [Int32] = 0");
      Assert.AreEqual(0, sample.Sequence.TimesEnumerated);
    }

    [TestMethod]
    public void ShowsItemsOfCollection()
    {
      _browser.ObjectToBrowse = new object[] {"a", null, new SampleChild()};

      Assert.AreEqual("[Object[]]", Root.Text);
      AssertChildren(Root, "0 [String] = \"a\"", "1 (null)", "2 [SampleChild]");
    }

    [TestMethod]
    public void ShowsItemsBeforeFailure()
    {
      _browser.ObjectToBrowse = new FailingCollection();

      AssertChildren(Root, "0 [Int32] = 1", "<InvalidOperationException: No more>");
    }

    [TestMethod]
    public void SelectedValueIsValueOfSelectedNode()
    {
      var sample = new Sample();
      var selectedValues = new List<object>();
      _browser.AfterSelect += (sender, e) => selectedValues.Add(_browser.SelectedValue);
      Assert.IsNull(_browser.SelectedValue);

      _browser.ObjectToBrowse = sample;
      _browser.SelectedNode = Root;
      _browser.SelectedNode = Find("Child");
      _browser.SelectedNode = Find("Broken");

      CollectionAssert.AreEqual(new object[] {sample, sample.Child, null}, selectedValues);
    }

    [TestMethod]
    public void RefreshReadsObjectAgain()
    {
      var sample = new Sample();
      _browser.ObjectToBrowse = sample;
      sample.Name = "changed";
      Assert.AreEqual("Name [String] = \"text\"", Find("Name").Text);

      _browser.ContextMenuStrip.Items.Cast<ToolStripItem>().Single(item => item.Text == "Refresh").PerformClick();
      Assert.AreEqual("Name [String] = \"changed\"", Find("Name").Text);

      _browser.ObjectToBrowse = null;
      Assert.AreEqual(0, _browser.Nodes.Count);
    }

    /// <summary>
    ///   The type names come from FriendlyName, which failed for a type nested in a generic one.
    /// </summary>
    [TestMethod]
    public void ShowsTypeNestedInGenericType()
    {
      _browser.ObjectToBrowse = new Dictionary<string, int>().Keys;

      Assert.AreEqual("[KeyCollection<String, Int32>]", Root.Text);
      Assert.AreEqual("KeyCollection<string, int>", typeof (Dictionary<string, int>.KeyCollection).FriendlyName(showDeclaringType: false));
    }

    [TestMethod]
    public void EntityViewerShowsSelectedNode()
    {
      var sample = new Sample();
      using (var viewer = new FrmEntityViewer(sample))
        ModalFormRunner.ShowAndClose(() => viewer.ShowDialog(), form =>
        {
          var browser = FindControls<ObjectBrowser>(form).Single();
          var propertyGrid = FindControls<PropertyGrid>(form).Single();
          Assert.AreSame(sample, browser.ObjectToBrowse);
          Assert.AreSame(sample, propertyGrid.SelectedObject);

          var child = browser.Nodes[0].Nodes.Cast<TreeNode>().Single(node => node.Text.StartsWith("Child"));
          browser.SelectedNode = child;
          Assert.AreSame(sample.Child, propertyGrid.SelectedObject);
          Assert.IsTrue(FindControls<StatusStrip>(form).SelectMany(strip => strip.Items.Cast<ToolStripItem>()).Any(item => item.Text == child.FullPath));
        });
    }

    private TreeNode Root
    {
      get { return _browser.Nodes[0]; }
    }

    private TreeNode Find(string name)
    {
      return Root.Nodes.Cast<TreeNode>().Single(node => node.Text.Split(' ')[0] == name);
    }

    private TreeNode Expand(string name)
    {
      var node = Find(name);
      node.Expand();
      return node;
    }

    private static List<string> TextsOf(TreeNodeCollection nodes)
    {
      return nodes.Cast<TreeNode>().Select(node => node.Text).ToList();
    }

    private static void AssertChildren(TreeNode node, params string[] expected)
    {
      Assert.AreEqual(string.Join(Environment.NewLine, expected), string.Join(Environment.NewLine, TextsOf(node.Nodes)));
    }

    private static IEnumerable<T> FindControls<T>(Control parent) where T : Control
    {
      return parent.Controls.Cast<Control>().SelectMany(control => FindControls<T>(control).Concat(new[] {control}.OfType<T>()));
    }

    public class SampleBase
    {
      public static int InheritedShared = 10;
      public int Inherited = 7;
      protected int InheritedProtected = 8;
    }

    public class Sample : SampleBase
    {
      public static int Shared = 9;
      private readonly int _secret = 42;
      public ConsoleColor color = ConsoleColor.Red;

      public Sample()
      {
        Child = new SampleChild();
        Name = "text";
        Sequence = new CountingSequence();
      }

      public string Name { get; set; }
      public string Missing { get; set; }
      public SampleChild Child { get; set; }
      public CountingSequence Sequence { get; private set; }

      public int[] Empty
      {
        get { return new int[0]; }
      }

      public List<int> Numbers
      {
        get { return new List<int> {5, 6}; }
      }

      public Dictionary<string, int> Lookup
      {
        get { return new Dictionary<string, int> {{"key", 3}}; }
      }

      public string Broken
      {
        get { throw new InvalidOperationException("No value"); }
      }

      public int WriteOnly
      {
        set { }
      }

      public string this[int index]
      {
        get { return index.ToString(CultureInfo.InvariantCulture) + _secret; }
      }
    }

    public class SampleChild
    {
      internal int TimesRead;

      public int Number
      {
        get { return ++TimesRead; }
      }
    }

    public class CountingSequence : IEnumerable
    {
      public int TimesEnumerated { get; private set; }

      public IEnumerator GetEnumerator()
      {
        TimesEnumerated++;
        yield return 1;
      }
    }

    public class FailingCollection : ICollection
    {
      public int Count
      {
        get { return 2; }
      }

      public object SyncRoot
      {
        get { return this; }
      }

      public bool IsSynchronized
      {
        get { return false; }
      }

      public void CopyTo(Array array, int index)
      {
        throw new NotSupportedException();
      }

      public IEnumerator GetEnumerator()
      {
        yield return 1;
        throw new InvalidOperationException("No more");
      }
    }
  }
}
