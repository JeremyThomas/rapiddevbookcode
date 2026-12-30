using AW.Test.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.DebugVisualizers.Tests
{
  /// <summary>
  ///   Not in DebugVisualizersTest, as that has static fields that need AdventureWorks. This also runs for the tests that need no database.
  /// </summary>
  [TestClass]
  public static class TestSetup
  {
    [AssemblyInitialize]
    public static void SetDataDirectory(TestContext testContext)
    {
      NorthwindDatabase.SetDataDirectory();
    }
  }
}
