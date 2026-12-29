using System.Linq;
using System.Web.DynamicData;
using AW.Data;
using AW.Data.EntityClasses;
using AW.Data.FactoryClasses;
using AW.Data.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SD.LLBLGen.Pro.DynamicDataSupportClasses;

namespace AW.Tests
{
  /// <summary>
  ///   Registers the AdventureWorks model as the AW Dynamic Data site does at start-up. Doesn't need the database.
  /// </summary>
  [TestClass, TestCategory("No database")]
  public class DynamicDataModelTest
  {
    private static MetaModel _model;

    [ClassInitialize]
    public static void RegisterModel(TestContext testContext)
    {
      LinqMetaData.Initialize();
      _model = new MetaModel(false);
      _model.RegisterContext(new LLBLGenProDataModelProvider(typeof(EntityType), new LinqMetaData(), new ElementCreator()),
        new ContextConfiguration {ScaffoldAllTables = true});
    }

    [TestMethod]
    public void EveryEntityHasAPrimaryKey()
    {
      var withoutPrimaryKey = _model.Tables.Where(table => table.PrimaryKeyColumns.Count == 0).Select(table => table.Name);
      Assert.AreEqual("", string.Join(", ", withoutPrimaryKey));
    }

    [TestMethod]
    public void SubtypeUsesItsInheritedPrimaryKey()
    {
      Assert.AreEqual("EmployeeID", _model.GetTable(typeof(SalesPersonEntity)).PrimaryKeyColumns.Single().Name);
      Assert.AreEqual("CustomerID", _model.GetTable(typeof(StoreEntity)).PrimaryKeyColumns.Single().Name);
    }

    [TestMethod]
    public void OneToOneRelationIsAForeignKeyOnOneSideOnly()
    {
      var primaryKeySide = _model.GetTable(typeof(SalesOrderDetailEntity)).GetColumn("SalesOrderHistory");
      var foreignKeySide = _model.GetTable(typeof(SalesOrderHistoryEntity)).GetColumn("SalesOrderDetail");
      Assert.IsInstanceOfType(primaryKeySide, typeof(MetaChildrenColumn));
      Assert.IsInstanceOfType(foreignKeySide, typeof(MetaForeignKeyColumn));
    }
  }
}
