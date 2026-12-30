using System.Collections;
using LINQPad;

namespace AW.LLBLGen.DataContextDriver.Queries
{
  /// <summary>
  ///   So that queries for the LINQPad 5 driver work, which has a grid of its own.
  /// </summary>
  public static class GridExtensions
  {
    /// <summary>
    ///   Shows the rows in LINQPad's grid. Entities can be edited there.
    /// </summary>
    /// <returns>Null, so that it can be the whole query of an expression.</returns>
    public static object DisplayInGrid(this IEnumerable enumerable)
    {
      enumerable.Dump(true);
      return null;
    }
  }
}
