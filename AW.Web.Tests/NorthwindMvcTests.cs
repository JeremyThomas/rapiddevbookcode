using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Web.Tests
{
  [TestClass]
  [TestCategory("Northwind")]
  public class NorthwindMvcTests : WebTestBase
  {
    protected override WebSite Site => WebSite.NorthwindMvc;

    [TestMethod]
    public async Task HomePageListsProducts()
    {
      await OpenHomePage();
      await Expect(Heading("AllProducts")).ToBeVisibleAsync();
      await Expect(Row("Chai")).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task DetailsShowsRelatedEntities()
    {
      await OpenHomePage();
      await Row("Chai").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions {Name = "Details"}).ClickAsync();
      await Expect(Heading("DetailsProduct")).ToBeVisibleAsync();
      await Expect(Page.GetByText("Exotic Liquids")).ToBeVisibleAsync();
      await Expect(Page.GetByText("Beverages")).ToBeVisibleAsync();
    }
  }
}
