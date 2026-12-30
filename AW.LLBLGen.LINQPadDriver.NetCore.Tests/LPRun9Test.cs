using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.LLBLGen.LINQPadDriver.NetCore.Tests
{
  /// <summary>
  ///   Runs the queries in LINQPad 9.
  /// </summary>
  [TestClass]
  public class LPRun9Test : LPRunTest
  {
    private static PortableLINQPad _linqPad;

    protected override PortableLINQPad LINQPad => _linqPad;

    [ClassInitialize]
    public static void CreatePortableLINQPad(TestContext testContext)
    {
      _linqPad = new PortableLINQPad(9);
    }

    [ClassCleanup]
    public static void DeletePortableLINQPad()
    {
      _linqPad?.Dispose();
    }
  }
}
