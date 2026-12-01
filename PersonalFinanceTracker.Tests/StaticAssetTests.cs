using System.Net;

namespace PersonalFinanceTracker.Tests;

/// <summary>
/// Caching and page-load checks behind the "no flicker between pages" fix.
/// Static files should be cached by the browser, pages with money on them never should be,
/// and the layout should tell the browser the right colour scheme before the CSS arrives.
/// </summary>
public sealed class StaticAssetTests(TestApp app) : IClassFixture<TestApp>
{
    [Fact]
    public async Task Versioned_css_is_cached_long_term()
    {
        var response = await app.Browser().GetAsync("/css/site.css?v=test");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cache = response.Headers.CacheControl;
        Assert.NotNull(cache);
        Assert.True(cache!.Public);
        Assert.Equal(TimeSpan.FromDays(365), cache.MaxAge);
    }

    [Fact]
    public async Task Fonts_are_served_and_cached_for_a_week()
    {
        var response = await app.Browser().GetAsync("/fonts/inter-variable.woff2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TimeSpan.FromDays(7), response.Headers.CacheControl?.MaxAge);
    }

    [Fact]
    public async Task Pages_are_still_never_cached()
    {
        var response = await app.Browser().GetAsync("/Auth/Login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Layout_preloads_fonts_and_states_the_real_colour_scheme()
    {
        var html = await app.Browser().GetStringAsync("/Auth/Login");

        // Signed-out pages use the default (dark) theme, so the browser should be told "dark",
        // not "dark light" - that combination flashed white on light-mode computers.
        Assert.Contains("<meta name=\"color-scheme\" content=\"dark\"", html);
        Assert.Contains("rel=\"preload\" href=\"/fonts/inter-variable.woff2\"", html);
        Assert.Contains("rel=\"preload\" href=\"/fonts/space-grotesk-variable.woff2\"", html);
    }
}
