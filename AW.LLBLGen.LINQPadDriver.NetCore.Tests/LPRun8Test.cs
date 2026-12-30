using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.LLBLGen.LINQPadDriver.NetCore.Tests
{
  /// <summary>
  ///   Runs the queries in LINQPad 8.
  /// </summary>
  /// <remarks>
  ///   LINQPad 8 is not supported any more, so it is often not installed. Unpack its portable version, and set LINQPad8Folder to that folder.
  /// </remarks>
  [TestClass]
  public class LPRun8Test : LPRunTest
  {
    private static PortableLINQPad _linqPad;

    protected override PortableLINQPad LINQPad => _linqPad;

    [ClassInitialize]
    public static void CreatePortableLINQPad(TestContext testContext)
    {
      _linqPad = new PortableLINQPad(8);
    }

    [ClassCleanup]
    public static void DeletePortableLINQPad()
    {
      _linqPad?.Dispose();
    }
  }
}
