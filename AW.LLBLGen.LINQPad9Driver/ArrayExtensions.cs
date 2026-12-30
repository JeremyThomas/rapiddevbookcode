using System.Linq;

namespace AW.LLBLGen.DataContextDriver.Queries
{
  /// <summary>
  ///   For use in queries only, so in a namespace of its own.
  /// </summary>
  public static class ArrayExtensions
  {
    /// <summary>
    ///   Without it, C# 14 chooses MemoryExtensions.Contains, and LLBLGen before 5.12.2 throws a NotSupportedException.
    ///   LLBLGen looks at the name of the method and not at its class, so it makes an IN of this one.
    /// </summary>
    public static bool Contains<T>(this T[] source, T value)
    {
      return Enumerable.Contains(source, value);
    }
  }
}
