using System.Data;
using System.Linq;
using AW.Data.EntityClasses;
using AW.Data.HelperClasses;
using AW.Helper;
using AW.Helper.LLBL;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.Linq;
using Northwind.DAL.SqlServer;
using SD.LLBLGen.Pro.LinqSupportClasses;

namespace AW.NetStandard.Tests
{
  /// <summary>
  ///   Shows that the .NET Standard build of the models works with the databases.
  /// </summary>
  [TestClass]
  public class DatabaseTest
  {
    [TestMethod, TestCategory("Northwind")]
    public void AllNorthwindEntitiesCanBeFetched()
    {
      using (var adapter = new DataAccessAdapter())
      {
        var errors = PersistanceDiagnostics.CheckAllEntitiesCanBeFetchedUsingLINQ<Northwind.DAL.EntityType>(new LinqMetaData(adapter), 1);
        Assert.AreEqual(string.Empty, errors.ToString());
      }
    }

    [TestMethod]
    public void AllAdventureWorksEntitiesCanBeFetched()
    {
      var errors = PersistanceDiagnostics.CheckAllEntitiesCanBeFetchedUsingLINQ<Data.EntityType>(new Data.Linq.LinqMetaData(), 30);
      Assert.AreEqual(string.Empty, errors.ToString());
    }

    [TestMethod, TestCategory("Northwind")]
    public void NorthwindPrefetchPath()
    {
      using (var adapter = new DataAccessAdapter())
      {
        var customer = new LinqMetaData(adapter).Customer.WithPath(path => path.Prefetch(c => c.Orders)).Single(c => c.CustomerId == "ALFKI");
        Assert.AreEqual("Alfreds Futterkiste", customer.CompanyName);
        Assert.AreEqual(6, customer.Orders.Count);
      }
    }

    [TestMethod, TestCategory("Northwind")]
    public void NorthwindSave()
    {
      using (var adapter = new DataAccessAdapter())
      {
        adapter.StartTransaction(IsolationLevel.ReadCommitted, "Test");
        try
        {
          var customer = new LinqMetaData(adapter).Customer.Single(c => c.CustomerId == "ALFKI");
          customer.CompanyName = "Test";
          Assert.IsTrue(adapter.SaveEntity(customer, true));
          Assert.AreEqual("Test", new LinqMetaData(adapter).Customer.Where(c => c.CustomerId == "ALFKI").Select(c => c.CompanyName).Single());
        }
        finally
        {
          adapter.Rollback();
        }
      }
    }

    [TestMethod]
    public void AdventureWorksSave()
    {
      using (var transaction = new Transaction(IsolationLevel.ReadCommitted, "Test"))
      {
        try
        {
          var addressType = new AddressTypeEntity();
          transaction.Add(addressType);
          Assert.IsTrue(addressType.FetchUsingPK(Data.AddressType.Home));
          addressType.Name = "Test";
          Assert.IsTrue(addressType.Save());
        }
        finally
        {
          transaction.Rollback();
        }
      }
    }

    /// <summary>
    ///   In this category as the build on GitHub has LocalDB too.
    /// </summary>
    [TestMethod, TestCategory("Northwind")]
    public void LocalDBInstancesAreFound()
    {
      CollectionAssert.Contains(DataHelper.GetSqlLocalDBAndLocalInstanceNames().ToList(), DataHelper.LocalDBInstancePrefix + "MSSQLLocalDB");
    }
  }
}
