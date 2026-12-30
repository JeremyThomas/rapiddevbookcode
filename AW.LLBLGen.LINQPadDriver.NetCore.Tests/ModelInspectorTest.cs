using System;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using AW.LLBLGen.DataContextDriver;
using AW.Test.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.SqlServer;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.LLBLGen.LINQPadDriver.NetCore.Tests
{
  [TestClass, TestCategory("No database")]
  public class ModelInspectorTest
  {
    private static readonly string NorthwindPath = PathOf(typeof (Northwind.DAL.Linq.LinqMetaData));
    private static readonly string NorthwindAdapterPath = PathOf(typeof (DataAccessAdapter));
    private static readonly string AdventureWorksPath = PathOf(typeof (Data.Linq.LinqMetaData));

    private string _folder;

    [TestInitialize]
    public void CreateFolder()
    {
      _folder = Directory.CreateTempSubdirectory("ModelInspectorTest").FullName;
    }

    [TestCleanup]
    public void DeleteFolder()
    {
      Directory.Delete(_folder, true);
    }

    [TestMethod]
    public void FindsAdapterModel()
    {
      using (var inspector = new ModelInspector(NorthwindPath))
      {
        CollectionAssert.AreEqual(new[] {"Northwind.DAL.Linq.LinqMetaData"}, inspector.GetQueryableTypes());
        Assert.IsTrue(inspector.IsAdapterModel());
      }
    }

    [TestMethod]
    public void FindsSelfServicingModel()
    {
      using (var inspector = new ModelInspector(AdventureWorksPath))
      {
        CollectionAssert.AreEqual(new[] {"AW.Data.Linq.LinqMetaData"}, inspector.GetQueryableTypes());
        Assert.IsFalse(inspector.IsAdapterModel());
      }
    }

    [TestMethod]
    public void FindsAdapter()
    {
      using (var inspector = new ModelInspector(NorthwindAdapterPath))
        CollectionAssert.AreEqual(new[] {typeof (DataAccessAdapter).FullName}, inspector.GetAdapterTypes());
    }

    [TestMethod]
    public void FindsFactory()
    {
      using (var inspector = new ModelInspector(PathOf(typeof (AdapterFactory))))
      {
        CollectionAssert.AreEqual(new[] {typeof (AdapterFactory).FullName}, inspector.GetFactoryTypes());
        CollectionAssert.AreEqual(new[] {nameof(AdapterFactory.Create)}, inspector.GetFactoryMethods(typeof (AdapterFactory).FullName));
      }
    }

    [TestMethod]
    public void AssemblyWithoutModelGivesReason()
    {
      using (var inspector = new ModelInspector(PathOf(typeof (Helper.GeneralHelper))))
        StringAssert.Contains(Assert.ThrowsExactly<ModelException>(() => inspector.GetQueryableTypes()).Message, "implements ILinqMetaData");
    }

    /// <summary>
    ///   As in the output folder of a class library.
    /// </summary>
    [TestMethod]
    public void MissingRuntimeGivesReason()
    {
      using (var inspector = new ModelInspector(CopyToFolder(NorthwindPath)))
        StringAssert.Contains(Assert.ThrowsExactly<ModelException>(() => inspector.GetQueryableTypes()).Message, "is not in " + _folder);
    }

    [TestMethod]
    public void NetFrameworkModelGivesReason()
    {
      var configuration = new DirectoryInfo(AppContext.BaseDirectory).Name;
      var path = Path.Combine(NorthwindDatabase.FindRepository(), "AW.Data", "bin", configuration, "AW.Data.dll");
      if (!File.Exists(path))
        Assert.Inconclusive(path + " doesn't exist. Build the solution.");
      using (var inspector = new ModelInspector(path))
        StringAssert.Contains(Assert.ThrowsExactly<ModelException>(() => inspector.GetQueryableTypes()).Message, ".NET Framework build");
    }

    [TestMethod]
    public void ModelIsNotLocked()
    {
      var path = CopyToFolder(NorthwindPath);
      CopyToFolder(PathOf(typeof (EntityBase2)));
      CopyToFolder(PathOf(typeof (Helper.GeneralHelper)));
      using (var inspector = new ModelInspector(path))
      {
        Assert.HasCount(1, inspector.GetQueryableTypes());
        foreach (var file in Directory.GetFiles(_folder))
          File.Delete(file);
      }
    }

    [TestMethod]
    [DataRow("5.6.0.0", false)]
    [DataRow("5.7.0.0", true)]
    [DataRow("5.12.0.0", true)]
    public void RuntimeHasOwnPrefetchExtensionsFrom57(string version, bool expected)
    {
      var runtime = new PersistedAssemblyBuilder(new AssemblyName(ModelInspector.RuntimeName) {Version = new Version(version)}, typeof (object).Assembly);
      runtime.DefineDynamicModule(ModelInspector.RuntimeName);
      runtime.Save(Path.Combine(_folder, ModelInspector.RuntimeName + ".dll"));
      Assert.AreEqual(expected, ModelInspector.HasOwnPrefetchExtensions(Path.Combine(_folder, "Model.dll")));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(@"C:\Missing\Model.dll")]
    public void NoRuntimeHasNoPrefetchExtensions(string modelPath)
    {
      Assert.IsFalse(ModelInspector.HasOwnPrefetchExtensions(modelPath));
    }

    private string CopyToFolder(string path)
    {
      var copy = Path.Combine(_folder, Path.GetFileName(path));
      File.Copy(path, copy);
      return copy;
    }

    private static string PathOf(Type type)
    {
      return type.Assembly.Location;
    }
  }

  /// <summary>
  ///   What an application can have to make its adapters.
  /// </summary>
  public static class AdapterFactory
  {
    public static IDataAccessAdapter Create(string connectionString)
    {
      return new DataAccessAdapter(connectionString);
    }

    public static IDataAccessAdapter CreateDefault()
    {
      return new DataAccessAdapter();
    }
  }
}
