using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Web.Tests
{
  public abstract class DynamicDataTestBase : WebTestBase
  {
    protected async Task HomePageLists(string title, params string[] tables)
    {
      await OpenHomePage();
      await Expect(Heading(title)).ToBeVisibleAsync();
      foreach (var table in tables)
        await Expect(Link(table)).ToBeVisibleAsync();
    }

    protected async Task OpenDetailsFromList(string table, string rowName)
    {
      await OpenHomePage();
      await Link(table).ClickAsync();
      await Expect(Heading(table)).ToBeVisibleAsync();

      await Row(rowName).GetByRole(AriaRole.Link, new LocatorGetByRoleOptions {Name = "Details"}).ClickAsync();
      await Page.WaitForURLAsync("**/Details.aspx?*");
      await Expect(Page.GetByText(rowName, new PageGetByTextOptions {Exact = true})).ToBeVisibleAsync();
    }
  }

  [TestClass]
  public class AdventureWorksDynamicDataTests : DynamicDataTestBase
  {
    protected override WebSite Site => WebSite.AdventureWorksDynamicData;

    [TestMethod, TestCategory("No database")]
    public Task HomePageListsTables() => HomePageLists("Adventure Works Dynamic Data Site", "AddressTypeEntity", "ProductEntity");

    [TestMethod]
    public Task ListOpensDetails() => OpenDetailsFromList("AddressTypeEntity", "Billing");
  }

  [TestClass]
  public class NorthwindDynamicDataTests : DynamicDataTestBase
  {
    protected override WebSite Site => WebSite.NorthwindDynamicData;

    [TestMethod, TestCategory("No database")]
    public Task HomePageListsTables() => HomePageLists("Northwind Dynamic Data Site", "CategoryEntity", "ProductEntity");

    [TestMethod, TestCategory("Northwind")]
    public Task ListOpensDetails() => OpenDetailsFromList("CategoryEntity", "Beverages");
  }
}
