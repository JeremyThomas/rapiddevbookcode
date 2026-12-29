using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.ServiceModel;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using AW.Helper;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Northwind.DAL.EntityClasses;
using Northwind.DAL.Interfaces;
using SD.LLBLGen.Pro.ORMSupportClasses;

namespace AW.Web.Tests
{
  /// <summary>
  ///   Runs copies of the two WCF hosts of the Northwind n-tier sample and calls their services.
  ///   They use a temporary copy of the Northwind database.
  /// </summary>
  [TestClass]
  public class WcfHostTests
  {
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(60);

    // Windows lets every user listen below this address. The hosts' own addresses need an administrator
    private static readonly string BaseAddress = $"http://localhost/Temporary_Listen_Addresses/{Guid.NewGuid():N}/";
    private static readonly string DataAddress = BaseAddress + "Data/";

    // The business host, getting its data from the other host or straight from the database
    private const string ThroughDataHost = "Business/";
    private const string InProcess = "BusinessInProcess/";

    private const string DatabaseCopy = "NorthwindWcfHostTests";

    // Only in the copy, to be sure that the hosts use that
    private const string MarkerCustomer = "COPYX";

    private static readonly List<Process> Hosts = new List<Process>();

    [ClassInitialize]
    public static void StartHosts(TestContext context)
    {
      try
      {
        CopyDatabase();
        var persistenceAddress = DataAddress + "NorthwindLLBLPersistence";
        StartHost(@"Northwind\DAL\Services.WCF.Host", "Northwind.DAL.Services.WCF.Host", "Data", persistenceAddress,
          new Dictionary<string, string> {{"WcfDataServiceUrl", DataAddress}});
        foreach (var host in new[] {ThroughDataHost, InProcess})
          StartHost(@"Northwind\Business\Northwind.Business.WCF.Host", "Northwind.Business.WCF.Host", host.TrimEnd('/'), BaseAddress + host + "NorthwindSvr",
            new Dictionary<string, string>
            {
              {"WCFUrl", BaseAddress + host},
              {"UseWcfDataService", host == ThroughDataHost ? "true" : "false"},
              {"WcfDataServiceNorthwindLLBLPersistenceUrl", persistenceAddress}
            });
        CheckThatHostsUseTheCopy();
      }
      catch
      {
        // MSTest doesn't run the class cleanup if this fails
        Cleanup();
        throw;
      }
    }

    [ClassCleanup]
    public static void Cleanup()
    {
      StopHosts();
      DropDatabaseCopy();
    }

    private static void StopHosts()
    {
      foreach (var host in Hosts)
        using (host)
          if (!host.HasExited)
          {
            host.Kill();
            host.WaitForExit();
          }
      Hosts.Clear();
    }

    [TestMethod]
    [DataRow(ThroughDataHost)]
    [DataRow(InProcess)]
    public void NorthwindSvrReads(string host)
    {
      CallSvr(host, service =>
      {
        service.GetProducts().Select(p => p.ProductName).Should().Contain("Chai");
        service.GetProductById(1).ProductName.Should().Be("Chai");
        service.GetProductCategories().Should().NotBeEmpty();
        service.GetSuppliers().Should().NotBeEmpty();
        service.GetOrderForACustomer("ALFKI").Should().NotBeEmpty().And.OnlyContain(o => o.CustomerId == "ALFKI");
      });
    }

    [TestMethod]
    [DataRow(ThroughDataHost)]
    [DataRow(InProcess)]
    public void SavesAndDeletesCustomer(string host)
    {
      CallSvr(host, service =>
      {
        service.InsertCustomer(new CustomerEntity {CustomerId = "ZZCUS", CompanyName = "Test"}, true);
        var customer = service.GetCustomers().Single(c => c.CustomerId == "ZZCUS");
        customer.City = "Taupo";
        service.UpdateCustomer(customer, true);
        Query("SELECT City FROM Customers WHERE CustomerID = 'ZZCUS'").Should().Be("Taupo");

        service.DeleteCustomer("ZZCUS", true);
        CountCustomers("ZZCUS").Should().Be(0);
      });
    }

    [TestMethod]
    [DataRow(ThroughDataHost)]
    [DataRow(InProcess)]
    public void SavesAndDeletesProduct(string host)
    {
      CallSvr(host, service =>
      {
        service.InsertProduct(new ProductEntity {ProductName = "Test product", Discontinued = false}, true);
        var product = service.GetProducts().Single(p => p.ProductName == "Test product");
        product.UnitPrice = 12;
        service.UpdateProduct(product, true);
        Query("SELECT UnitPrice FROM Products WHERE ProductName = 'Test product'").Should().Be(12m);

        service.DeleteProduct(product.ProductId, true);
        Query("SELECT COUNT(*) FROM Products WHERE ProductName = 'Test product'").Should().Be(0);
      });
    }

    [TestMethod]
    [DataRow(ThroughDataHost)]
    [DataRow(InProcess)]
    public void SavesAndDeletesOrderWithDetails(string host)
    {
      CallSvr(host, service =>
      {
        service.CreateOrder(new OrderEntity {CustomerId = MarkerCustomer, ShipName = "Test order"}, new[] {CreateDetail(1), CreateDetail(2), CreateDetail(3)});
        var order = service.GetOrderForACustomer(MarkerCustomer).Single(o => o.ShipName == "Test order");
        var details = service.GetOrderDetailForAnOrder(order.OrderId);
        details.Select(d => d.ProductId).Should().BeEquivalentTo(new[] {1, 2, 3});

        order.ShipCity = "Napier";
        var changedDetail = details.Single(d => d.ProductId == 1);
        changedDetail.Quantity = 7;
        service.UpdateOrder(order, new[] {changedDetail}, true);
        Query($"SELECT ShipCity FROM Orders WHERE OrderID = {order.OrderId}").Should().Be("Napier");
        Query($"SELECT Quantity FROM [Order Details] WHERE ProductID = 1 AND OrderID = {order.OrderId}").Should().Be((short) 7);

        service.DeleteAnOrderDetailFromAnOrder(order.OrderId, 1, true);
        Query($"SELECT COUNT(*) FROM [Order Details] WHERE OrderID = {order.OrderId}").Should().Be(2);

        service.DeleteOrder(order.OrderId, true);
        Query($"SELECT COUNT(*) FROM Orders WHERE OrderID = {order.OrderId}").Should().Be(0);
      });
    }

    [TestMethod]
    [DataRow(ThroughDataHost)]
    [DataRow(InProcess)]
    public void DoesNotSaveOrderIfDetailFails(string host)
    {
      const int unknownProduct = -1;
      Action createOrder = () => CallSvr(host, service =>
        service.CreateOrder(new OrderEntity {CustomerId = MarkerCustomer, ShipName = "Wrong order"}, new[] {CreateDetail(1), CreateDetail(unknownProduct)}));
      createOrder.Should().Throw<FaultException<ExceptionDetail>>();
      Query("SELECT COUNT(*) FROM Orders WHERE ShipName = 'Wrong order'").Should().Be(0);
    }

    [TestMethod]
    [DataRow(ThroughDataHost)]
    [DataRow(InProcess)]
    public void CommitSavesDeferredChangesOnce(string host)
    {
      CallSvr(host, service =>
      {
        service.InsertCustomer(new CustomerEntity {CustomerId = "ZZDEF", CompanyName = "Deferred"}, false);
        CountCustomers("ZZDEF").Should().Be(0);
        service.Commit();
        CountCustomers("ZZDEF").Should().Be(1);
        // Would insert the customer again if it was still in the unit of work
        service.Commit();

        service.DeleteCustomer("ZZDEF", false);
        CountCustomers("ZZDEF").Should().Be(1);
        service.Commit();
        CountCustomers("ZZDEF").Should().Be(0);
      });
    }

    [TestMethod]
    public void NorthwindServiceReads()
    {
      CallService(service =>
      {
        var customers = service.GetAllCustomers();
        customers.Count.Should().BePositive();
        service.GetStatistics().NumberOfCustomers.Should().Be(customers.Count);
        service.GetAllCustomersFilteredOnProduct(1).Count.Should().BePositive();
      });
    }

    [TestMethod]
    public void NorthwindServiceCommitsUnitOfWork()
    {
      CallService(service =>
      {
        var customer = service.GetCustomerWithFullOrders("ALFKI");
        customer.ContactTitle = "Test title";
        var order = customer.Orders.First();
        order.ShipCity = "Test city";
        var unitOfWork = new UnitOfWork2();
        unitOfWork.AddForSave(customer);
        service.CommitCustomerManagerChanges(unitOfWork).Should().BeTrue();
        Query("SELECT ContactTitle FROM Customers WHERE CustomerID = 'ALFKI'").Should().Be("Test title");
        Query($"SELECT ShipCity FROM Orders WHERE OrderID = {order.OrderId}").Should().Be("Test city");
      });
    }

    [TestMethod]
    public async Task ODataServiceReads()
    {
      using (var client = new HttpClient())
        (await client.GetStringAsync(DataAddress + "NorthwindODataService/Product?$filter=ProductId%20eq%201")).Should().Contain("Chai");
    }

    private static OrderDetailEntity CreateDetail(int productId)
    {
      return new OrderDetailEntity {ProductId = productId, Quantity = 1, UnitPrice = 1, Discount = 0};
    }

    private static void CallSvr(string host, Action<INorthwindSvr> action)
    {
      Call(host + "NorthwindSvr", action);
    }

    private static void CallService(Action<INorthwindService> action)
    {
      Call(ThroughDataHost + "NorthwindService", action);
    }

    private static void Call<T>(string address, Action<T> action)
    {
      var factory = new ChannelFactory<T>(WcfUtility.CreateBasicHttpBinding(), new EndpointAddress(BaseAddress + address));
      try
      {
        action(factory.CreateChannel());
      }
      finally
      {
        // Not Close, as that can hide the exception of a call that failed
        factory.Abort();
      }
    }

    /// <summary>
    ///   Runs before all tests, so that none of them can write to the real database.
    /// </summary>
    private static void CheckThatHostsUseTheCopy()
    {
      foreach (var host in new[] {ThroughDataHost, InProcess})
      {
        CallSvr(host, service => service.GetCustomers().Select(c => c.CustomerId).Should().Contain(MarkerCustomer, "NorthwindSvr must use the copy"));
        Call<INorthwindService>(host + "NorthwindService",
          service => service.GetAllCustomers().Cast<CustomerEntity>().Select(c => c.CustomerId).Should().Contain(MarkerCustomer, "NorthwindService must use the copy"));
      }
    }

    private static void CopyDatabase()
    {
      DropDatabaseCopy();
      var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DatabaseCopy);
      Query($@"
DECLARE @data sysname = (SELECT name FROM Northwind.sys.database_files WHERE type = 0), @log sysname = (SELECT name FROM Northwind.sys.database_files WHERE type = 1);
BACKUP DATABASE Northwind TO DISK = '{path}.bak' WITH COPY_ONLY, INIT;
RESTORE DATABASE {DatabaseCopy} FROM DISK = '{path}.bak' WITH MOVE @data TO '{path}.mdf', MOVE @log TO '{path}.ldf', REPLACE;", "master");
      File.Delete(path + ".bak");
      Query($"INSERT Customers (CustomerID, CompanyName) VALUES ('{MarkerCustomer}', 'Only in the copy')");
    }

    private static void DropDatabaseCopy()
    {
      Query($"IF DB_ID('{DatabaseCopy}') IS NOT NULL BEGIN ALTER DATABASE {DatabaseCopy} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {DatabaseCopy}; END", "master");
    }

    private static int CountCustomers(string customerId)
    {
      return (int) Query($"SELECT COUNT(*) FROM Customers WHERE CustomerID = '{customerId}'");
    }

    private static object Query(string sql, string database = DatabaseCopy)
    {
      var connectionString = new SqlConnectionStringBuilder {DataSource = WebSite.DatabaseServer, InitialCatalog = database, IntegratedSecurity = true, Pooling = false};
      using (var connection = new SqlConnection(connectionString.ConnectionString))
      using (var command = new SqlCommand(sql, connection))
      {
        connection.Open();
        return command.ExecuteScalar();
      }
    }

    private static void StartHost(string folder, string name, string copyName, string address, IDictionary<string, string> settings)
    {
      // Uses the configuration, Debug or Release, that the tests were built with
      var configuration = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).Name;
      var source = Path.Combine(WebSite.FindRepository(), folder, "bin", configuration);
      if (!File.Exists(Path.Combine(source, name + ".exe")))
        throw new InvalidOperationException($"{folder} hasn't been built. Build the main solution first.");

      var target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Hosts", copyName);
      if (Directory.Exists(target)) Directory.Delete(target, true);
      Directory.CreateDirectory(target);
      foreach (var file in Directory.GetFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));

      var configFile = Path.Combine(target, name + ".exe.config");
      var config = XDocument.Load(configFile);
      // Don't write to the trace file in C:\temp
      config.Root.Element("system.diagnostics")?.Remove();
      foreach (var setting in settings)
        config.Root.Element("appSettings").Elements("add").Single(e => (string) e.Attribute("key") == setting.Key).SetAttributeValue("value", setting.Value);
      ConfigureDatabase(config);
      config.Save(configFile);

      var host = Process.Start(new ProcessStartInfo(Path.Combine(target, name + ".exe")) {WorkingDirectory = target, WindowStyle = ProcessWindowStyle.Minimized});
      Hosts.Add(host);
      WaitUntilRunning(host, name, address);
    }

    private static void ConfigureDatabase(XDocument config)
    {
      foreach (var setting in config.Root.Element("connectionStrings").Elements("add"))
      {
        var connectionString = new SqlConnectionStringBuilder((string) setting.Attribute("connectionString")) {DataSource = WebSite.DatabaseServer, InitialCatalog = DatabaseCopy};
        setting.SetAttributeValue("connectionString", connectionString.ConnectionString);
      }

      // The generated SQL has the catalog name of the model. Without this it uses the real database, whatever the connection string says
      const string overwrites = "sqlServerCatalogNameOverwrites";
      var sections = config.Root.Element("configSections");
      if (sections == null) config.Root.AddFirst(sections = new XElement("configSections"));
      sections.Add(new XElement("section", new XAttribute("name", overwrites), new XAttribute("type", typeof(System.Configuration.NameValueFileSectionHandler).AssemblyQualifiedName)));
      sections.AddAfterSelf(new XElement(overwrites, new XElement("add", new XAttribute("key", "Northwind"), new XAttribute("value", ""))));
    }

    private static void WaitUntilRunning(Process host, string name, string address)
    {
      var stopwatch = Stopwatch.StartNew();
      using (var client = new HttpClient {Timeout = StartTimeout})
        while (true)
        {
          try
          {
            using (var response = client.GetAsync(address).GetAwaiter().GetResult())
              if (response.IsSuccessStatusCode) return;
          }
          catch (HttpRequestException)
          {
            // Nothing listens on port 80 yet
          }
          if (host.HasExited || stopwatch.Elapsed > StartTimeout) throw new InvalidOperationException($"{name} didn't start listening on {address}.");
          Thread.Sleep(200);
        }
    }
  }
}
