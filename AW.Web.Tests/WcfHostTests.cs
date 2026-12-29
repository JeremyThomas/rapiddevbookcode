using System;
using System.Collections.Generic;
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

namespace AW.Web.Tests
{
  /// <summary>
  ///   Runs copies of the two WCF hosts of the Northwind n-tier sample and calls their services. Doesn't change any data.
  /// </summary>
  [TestClass]
  public class WcfHostTests
  {
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(60);

    // Windows lets every user listen below this address. The hosts' own addresses need an administrator
    private static readonly string BaseAddress = $"http://localhost/Temporary_Listen_Addresses/{Guid.NewGuid():N}/";
    private static readonly string DataAddress = BaseAddress + "Data/";
    private static readonly string BusinessAddress = BaseAddress + "Business/";

    private static readonly List<Process> Hosts = new List<Process>();

    [ClassInitialize]
    public static void StartHosts(TestContext context)
    {
      try
      {
        StartHost(@"Northwind\DAL\Services.WCF.Host", "Northwind.DAL.Services.WCF.Host", DataAddress + "NorthwindLLBLPersistence",
          new Dictionary<string, string> {{"WcfDataServiceUrl", DataAddress}});
        // NorthwindSvr gets its data from the other host
        StartHost(@"Northwind\Business\Northwind.Business.WCF.Host", "Northwind.Business.WCF.Host", BusinessAddress + "NorthwindSvr",
          new Dictionary<string, string>
          {
            {"WCFUrl", BusinessAddress},
            {"UseWcfDataService", "true"},
            {"WcfDataServiceNorthwindLLBLPersistenceUrl", DataAddress + "NorthwindLLBLPersistence"}
          });
      }
      catch
      {
        // MSTest doesn't run the class cleanup if this fails
        StopHosts();
        throw;
      }
    }

    [ClassCleanup]
    public static void StopHosts()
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
    public void NorthwindSvrReadsThroughTheOtherHost()
    {
      Call<INorthwindSvr>("NorthwindSvr", service =>
      {
        service.GetProducts().Select(p => p.ProductName).Should().Contain("Chai");
        service.GetProductById(1).ProductName.Should().Be("Chai");
        service.GetProductCategories().Should().NotBeEmpty();
        service.GetSuppliers().Should().NotBeEmpty();
        service.GetCustomers().Should().NotBeEmpty();
        service.GetOrderForACustomer("ALFKI").Should().NotBeEmpty().And.OnlyContain(o => o.CustomerId == "ALFKI");
      });
    }

    [TestMethod]
    public void NorthwindSvrReadsOrderDetails()
    {
      OrderEntity order = null;
      Call<INorthwindService>("NorthwindService", service => order = service.GetCustomerWithFullOrders("ALFKI").Orders.First(o => o.OrderDetails.Count > 0));
      Call<INorthwindSvr>("NorthwindSvr", service =>
        service.GetOrderDetailForAnOrder(order.OrderId).Select(d => d.ProductId).Should().BeEquivalentTo(order.OrderDetails.Select(d => d.ProductId)));
    }

    [TestMethod]
    public void NorthwindServiceReads()
    {
      Call<INorthwindService>("NorthwindService", service =>
      {
        var customers = service.GetAllCustomers();
        customers.Count.Should().BePositive();
        service.GetStatistics().NumberOfCustomers.Should().Be(customers.Count);
        service.GetAllCustomersFilteredOnProduct(1).Count.Should().BePositive();
      });
    }

    [TestMethod]
    public async Task ODataServiceReads()
    {
      using (var client = new HttpClient())
        (await client.GetStringAsync(DataAddress + "NorthwindODataService/Product?$filter=ProductId%20eq%201")).Should().Contain("Chai");
    }

    private static void Call<T>(string name, Action<T> action)
    {
      using (var factory = new ChannelFactory<T>(WcfUtility.CreateBasicHttpBinding(), new EndpointAddress(BusinessAddress + name)))
        action(factory.CreateChannel());
    }

    private static void StartHost(string folder, string name, string address, IDictionary<string, string> settings)
    {
      // Uses the configuration, Debug or Release, that the tests were built with
      var configuration = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).Name;
      var source = Path.Combine(WebSite.FindRepository(), folder, "bin", configuration);
      if (!File.Exists(Path.Combine(source, name + ".exe")))
        throw new InvalidOperationException($"{folder} hasn't been built. Build the main solution first.");

      var target = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Hosts", name);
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
      config.Save(configFile);

      var host = Process.Start(new ProcessStartInfo(Path.Combine(target, name + ".exe")) {WorkingDirectory = target, WindowStyle = ProcessWindowStyle.Minimized});
      Hosts.Add(host);
      WaitUntilRunning(host, name, address);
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
