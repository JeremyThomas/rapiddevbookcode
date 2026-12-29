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

    /// <summary>
    ///   Which applications there are depends on the IIS Express configuration of the user.
    /// </summary>
    [TestMethod]
    public async Task DetailsShowsTheApplicationOfItsRow()
    {
      await OpenHomePage();
      var rows = Page.Locator("tr", new PageLocatorOptions {Has = Link("Details")});
      var count = await rows.CountAsync();
      if (count == 0) Assert.Inconclusive("IIS Express has no applications in its configuration.");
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
    public async Task DetailsOfUnknownApplicationIsNotFound()
    {
      var response = await Page.GotoAsync("/Home/Details?path=/unknown");
      response.Status.Should().Be(404);
    }
  }
}
