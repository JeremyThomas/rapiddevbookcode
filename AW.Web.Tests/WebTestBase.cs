using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AW.Web.Tests
{
  /// <summary>
  ///   Gives each test a new page in a browser that the tests share.
  /// </summary>
  [TestClass]
  public abstract class WebTestBase
  {
    // The first visit to a page compiles it
    private const float TimeoutInMilliseconds = 60000;

    private static IPlaywright _playwright;
    private static IBrowser _browser;
    private IBrowserContext _context;

    protected abstract WebSite Site { get; }

    protected IPage Page { get; private set; }

    [TestInitialize]
    public async Task OpenBrowser()
    {
      if (_playwright == null) _playwright = await Playwright.CreateAsync();
      // Edge is part of Windows, so there is no browser to download
      if (_browser == null) _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions {Channel = "msedge"});
      _context = await _browser.NewContextAsync(new BrowserNewContextOptions {BaseURL = Site.Address.ToString()});
      _context.SetDefaultTimeout(TimeoutInMilliseconds);
      Page = await _context.NewPageAsync();
    }

    [TestCleanup]
    public async Task CloseContext()
    {
      if (_context != null) await _context.CloseAsync();
    }

    protected async Task OpenHomePage()
    {
      var response = await Page.GotoAsync("/");
      response.Status.Should().Be(200, await Page.TitleAsync());
    }

    protected static ILocatorAssertions Expect(ILocator locator)
    {
      return Assertions.Expect(locator);
    }

    protected ILocator Link(string name)
    {
      return Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions {Name = name, Exact = true});
    }

    protected ILocator Heading(string name)
    {
      return Page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions {Name = name, Exact = true});
    }

    /// <summary>
    ///   The table row that has a cell with this text.
    /// </summary>
    protected ILocator Row(string cellText)
    {
      // Only the row's own cells, as AW.WebDbEditor has tables in tables
      return Page.Locator($"xpath=//tr[td[normalize-space()='{cellText}']]");
    }

    internal static async Task CloseBrowser()
    {
      if (_browser != null) await _browser.CloseAsync();
      _playwright?.Dispose();
      _browser = null;
      _playwright = null;
    }
  }

  [TestClass]
  public static class TestRun
  {
    [AssemblyCleanup]
    public static async Task Cleanup()
    {
      try
      {
        await WebTestBase.CloseBrowser();
      }
      finally
      {
        WebSite.StopAll();
      }
    }
  }
}
