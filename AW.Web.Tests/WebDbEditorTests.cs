using System.Threading.Tasks;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Web.Tests
{
  [TestClass]
  public class WebDbEditorTests : WebTestBase
  {
    protected override WebSite Site => WebSite.WebDbEditor;

    private ILocator EntityTypes => Page.GetByRole(AriaRole.Combobox);

    [TestMethod, TestCategory("No database")]
    public async Task HomePageListsEntityTypes()
    {
      await OpenHomePage();
      await Expect(Heading("Database editor")).ToBeVisibleAsync();
      await EntityTypes.SelectOptionAsync("AddressType");
      await Expect(EntityTypes).ToHaveValueAsync("AddressType");
    }

    [TestMethod]
    public async Task ListAllOpensEntity()
    {
      await OpenHomePage();
      await EntityTypes.SelectOptionAsync("AddressType");
      await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions {Name = "List all"}).ClickAsync();
      await Expect(Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions {Name = "Add new"})).ToBeVisibleAsync();

      await Row("Billing").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions {Name = "View"}).ClickAsync();
      await Page.WaitForURLAsync("**/ViewExisting.aspx?*");
      await Expect(Page.Locator("[id$=_lblName]")).ToHaveTextAsync("Billing");
    }
  }
}
