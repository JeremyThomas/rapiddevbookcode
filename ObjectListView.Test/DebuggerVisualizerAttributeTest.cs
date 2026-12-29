using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;

namespace JesseJohnston.Test
{
  [TestFixture]
  public class DebuggerVisualizerAttributeTest
  {
    /// <summary>
    /// The attributes have the names as text, so the compiler doesn't notice when a type or the assembly version changes.
    /// </summary>
    [TestCase(typeof (ObjectListView))]
    [TestCase(typeof (ObjectListView<>))]
    public void NamesMatchTheTypes(Type viewType)
    {
      var attribute = viewType.GetCustomAttributes(typeof (DebuggerVisualizerAttribute), false).Cast<DebuggerVisualizerAttribute>().Single();

      Assert.AreEqual(typeof (ObjectListViewVisualizer).AssemblyQualifiedName, attribute.VisualizerTypeName);
      Assert.AreEqual(typeof (ObjectListViewVisualizerObjectSource).AssemblyQualifiedName, attribute.VisualizerObjectSourceTypeName);
    }
  }
}
