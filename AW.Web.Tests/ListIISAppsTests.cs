using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Web.Tests
{
  [TestClass]
  [TestCategory("No database")]
  public class ListIISAppsTests : WebTestBase
  {
    protected override WebSite Site => WebSite.ListIISApps;

    [TestMethod]
    public async Task HomePageShowsTheList()
    {
      await OpenHomePage();
      await Expect(Heading("List Of Applications on IIS (localhost)")).ToBeVisibleAsync();
      await Expect(Page.GetByRole(AriaRole.Columnheader, new PageGetByRoleOptions {Name = "PhysicalPath"})).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task DetailsShowsTheApplicationOfItsRow()
    {
      await OpenHomePage();
      var rows = Page.Locator("tr", new PageLocatorOptions {Has = Link("Details")});
      var count = await rows.CountAsync();
      count.Should().Be(3);
      for (var i = 0; i < count; i++)
      {
        var physicalPath = (await rows.Nth(i).Locator("td").Nth(1).InnerTextAsync()).Trim();
        await rows.Nth(i).GetByRole(AriaRole.Link, new LocatorGetByRoleOptions {Name = "Details", Exact = true}).ClickAsync();
        await Expect(Heading("Application details")).ToBeVisibleAsync();
        await Expect(Page.GetByText("PhysicalPath: " + physicalPath, new PageGetByTextOptions {Exact = true})).ToBeVisibleAsync();
        await Page.GoBackAsync();
      }
    }

    [TestMethod]
    public async Task DetailsShowsTheLastSectionOfAGroup()
    {
      await OpenDetails(IISExpressHome.WorkingApplication);
      await Expect(Row("System.Configuration.AppSettingsSection")).ToBeVisibleAsync();
    }

    [TestMethod]
    public async Task DetailsShowsWhyTheConfigurationIsInvalid()
    {
      await OpenDetails(IISExpressHome.InvalidApplication);
      await Expect(Page.Locator("td", new PageLocatorOptions {HasText = "nme"}).First).ToBeVisibleAsync();
    }

    private async Task OpenDetails(string path)
    {
      var response = await Page.GotoAsync("/Home/Details?path=" + path);
      response.Status.Should().Be(200, await Page.TitleAsync());
    }

    [TestMethod]
    public async Task DetailsOfUnknownApplicationIsNotFound()
    {
      var response = await Page.GotoAsync("/Home/Details?path=/unknown");
      response.Status.Should().Be(404);
    }
  }
}
