using Microsoft.AspNetCore.Authentication;

using repro_dotnet__aspnetcore_fallback_policy.Auth;
using repro_dotnet__aspnetcore_fallback_policy.Client.Pages;
using repro_dotnet__aspnetcore_fallback_policy.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services
    .AddAuthentication(HelloCookieAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, HelloCookieAuthenticationHandler>(
        HelloCookieAuthenticationHandler.SchemeName,
        static _ => { });
builder.Services.AddAuthorizationBuilder()
    // standard default policy for when `[Authorize]` is used
    .AddDefaultPolicy("Default", p => p.RequireAuthenticatedUser())
    // standard fallback policy for when neither `[Authorize]` nor `[AllowAnonymous]` is used
    .AddFallbackPolicy("Fallback", p => p.RequireAuthenticatedUser())
    ;

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets()
    // This is needed, because the fallback policy applies to all endpoints
    .AllowAnonymous();
app.MapGet(
    "/auth/sign-in",
    (HttpContext httpContext, string? returnUrl) =>
    {
        httpContext.Response.Cookies.Append(
            HelloCookieAuthenticationHandler.CookieName,
            HelloCookieAuthenticationHandler.CookieValue,
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = httpContext.Request.IsHttps,
            });

        return Results.LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/auth" : returnUrl);
    }).AllowAnonymous();
app.MapGet(
    "/auth/sign-out",
    (HttpContext httpContext, string? returnUrl) =>
    {
        httpContext.Response.Cookies.Delete(HelloCookieAuthenticationHandler.CookieName);

        return Results.LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/auth" : returnUrl);
    }).AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(repro_dotnet__aspnetcore_fallback_policy.Client._Imports).Assembly)
    // if we don't set this, the fallback policy prevents any Blazor routing
    /* see https://github.com/dotnet/aspnetcore/issues/52063
       and https://github.com/dotnet/AspNetCore.Docs/issues/31931 */
    .AllowAnonymous();

app.Run();
