using System;
using System.Data.SqlClient;
using System.Linq;
using AW.Data.CollectionClasses;
using AW.Data.DaoClasses;
using AW.Data.EntityClasses;
using AW.Data.HelperClasses;
using AW.Data.Linq;
using AW.Helper.LLBL;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SD.LLBLGen.Pro.ORMSupportClasses;
using IsolationLevel = System.Data.IsolationLevel;

namespace AW.Tests
{
  /// <summary>
  ///   Checks what a cascading delete leaves in the database, from a connection of its own.
  /// </summary>
  [TestClass]
  public class CascadeDeleteTransactionTest
  {
    private string _name;

    [TestInitialize]
    public void AddCategory()
    {
      _name = "Test " + Guid.NewGuid();
      Execute("insert Production.ProductCategory (Name) values (@name);" +
              "insert Production.ProductSubcategory (ProductCategoryID, Name) values (scope_identity(), @name)");
    }

    [TestCleanup]
    public void RemoveCategory()
    {
      Execute("delete Production.ProductSubcategory where Name = @name; delete Production.ProductCategory where Name = @name");
    }

    [TestMethod]
    public void SaveWithoutTransactionCommitsTest()
    {
      var categories = new ProductCategoryCollection {RemovedEntitiesTracker = new ProductCategoryCollection()};
      categories.GetMulti(ProductCategoryFields.Name == _name);
      categories.Remove(categories.Single());

      EntityHelper.Save(categories, true);

      Assert.AreEqual(0, CountCategories());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void DataScopeSaveCommitsTest(bool saveCollection)
    {
      RemoveCategoryInDataScope(new LinqMetaData(), saveCollection);

      Assert.AreEqual(0, CountCategories());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void DataScopeSaveLeavesTransactionToCallerTest(bool saveCollection)
    {
      using (var transaction = new Transaction(IsolationLevel.ReadCommitted, "Test"))
      {
        RemoveCategoryInDataScope(new LinqMetaData(transaction), saveCollection);
        transaction.Rollback();
      }

      Assert.AreEqual(1, CountCategories());
    }

    /// <summary>
    ///   The product is part of an assembly, so its delete fails after other rows have been deleted.
    /// </summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void FailedDataScopeSaveReleasesItsLocksTest(bool saveCollection)
    {
      var metaData = new LinqMetaData();
      var dataScope = new GeneralEntityCollectionDataScope(metaData);
      var products = dataScope.FetchData(metaData.Product.Where(p => p.ProductNumber == "BE-2349"));
      products.Remove(products.Single());

      Assert.ThrowsExactly<ORMQueryExecutionException>(() => dataScope.Save(saveCollection ? products : null, true));

      Assert.AreNotEqual(0, Execute("select count(*) from Production.BillOfMaterials with (tablock)"));
    }

    private void RemoveCategoryInDataScope(LinqMetaData metaData, bool saveCollection)
    {
      var dataScope = new GeneralEntityCollectionDataScope(metaData);
      var categories = dataScope.FetchData(metaData.ProductCategory.Where(c => c.Name == _name));
      categories.Remove(categories.Single());
      dataScope.Save(saveCollection ? categories : null, true);
    }

    private int CountCategories()
    {
      return Execute("select count(*) from Production.ProductCategory where Name = @name");
    }

    private int Execute(string sql)
    {
      using (var connection = new CommonDaoBase().CreateConnection())
      using (var command = connection.CreateCommand())
      {
        command.CommandText = "set lock_timeout 2000; " + sql;
        command.Parameters.Add(new SqlParameter("@name", _name));
        connection.Open();
        return Convert.ToInt32(command.ExecuteScalar());
      }
    }
  }
}
