#if !NETFRAMEWORK
using System;
using System.Data;
using System.Data.Common;

namespace AW.Helper
{
  /// <summary>
  ///   Calls System.Data.Common.DbProviderFactories, which every .NET has but .NET Standard 2.0 doesn't.
  /// </summary>
  internal static class DbProviderFactories
  {
    private static readonly Type Factories = typeof (DbProviderFactory).Assembly.GetType("System.Data.Common.DbProviderFactories", true);

    private static readonly Func<string, DbProviderFactory> GetFactoryByName = Method<Func<string, DbProviderFactory>>("GetFactory", typeof (string));
    private static readonly Func<DataRow, DbProviderFactory> GetFactoryByRow = Method<Func<DataRow, DbProviderFactory>>("GetFactory", typeof (DataRow));
    private static readonly Func<DataTable> GetClasses = Method<Func<DataTable>>("GetFactoryClasses");

    public static DbProviderFactory GetFactory(string providerInvariantName)
    {
      return GetFactoryByName(providerInvariantName);
    }

    public static DbProviderFactory GetFactory(DataRow providerRow)
    {
      return GetFactoryByRow(providerRow);
    }

    public static DataTable GetFactoryClasses()
    {
      return GetClasses();
    }

    public static void RegisterFactory(string providerInvariantName, string factoryTypeAssemblyQualifiedName)
    {
      // Not a field, as .NET Framework doesn't have this method
      Method<Action<string, string>>("RegisterFactory", typeof (string), typeof (string))(providerInvariantName, factoryTypeAssemblyQualifiedName);
    }

    private static T Method<T>(string name, params Type[] parameterTypes) where T : Delegate
    {
      var method = Factories.GetMethod(name, parameterTypes) ?? throw new MissingMethodException(Factories.FullName, name);
      return (T) method.CreateDelegate(typeof (T));
    }
  }
}
#endif
