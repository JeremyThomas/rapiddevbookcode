using System;
using LINQPad.Extensibility.DataContext;

namespace AW.LLBLGen.DataContextDriver
{
  internal static class DatabaseInfoExtensions
  {
    extension(IDatabaseInfo databaseInfo)
    {
      /// <summary>
      ///   LINQPad 5 has this property, but LINQPad on .NET doesn't. The provider is empty if nobody chose another one.
      /// </summary>
      public bool IsSqlServer => string.IsNullOrEmpty(databaseInfo.Provider) || databaseInfo.Provider.EndsWith(".SqlClient", StringComparison.OrdinalIgnoreCase);
    }
  }
}
