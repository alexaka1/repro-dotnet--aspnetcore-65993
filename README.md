# repro-dotnet--aspnetcore-fallback-policy

This project was created with:

```bash
dotnet new blazor -o ./repro-dotnet--aspnetcore-fallback-policy -int Auto -ai false
```

## What this repro changes

- Adds a minimal authentication scheme that treats the user as signed in only when the `hello-auth` cookie exists with the value `hello`.
- Adds an `/auth` page where the user can sign in and sign out.
- Enables ASP.NET Core authorization with both a default policy and a fallback policy that require an authenticated user.
- Marks `MapRazorComponents(...)`, `MapStaticAssets()`, and the sign-in/sign-out endpoints as `AllowAnonymous()`.

## Issue being reproduced

When an ASP.NET Core fallback policy is configured to require authentication, the Blazor Web App can still fail to switch to the WebAssembly side of `InteractiveAuto` rendering for anonymous users.

Even though both of these endpoints are explicitly anonymous:

- `app.MapStaticAssets().AllowAnonymous()`
- `app.MapRazorComponents<App>(...).AllowAnonymous()`

the WebAssembly render mode still fails to load for an anonymous user.

The observed failure is that a hashed framework asset under `/_framework/` is requested and returns `401 Unauthorized`, for example:

```text
https://localhost:7112/_framework/resource-collection.9RAE4.js
```

The exact hash changes between builds. In the failing anonymous state, the response is:

```text
HTTP/2 401
```

Because that module fails to load, the page shows the Blazor error UI and WebAssembly never takes over.

## Reproduce

1. Run the app and open `https://localhost:7112`.
2. Open the `Counter` page.
3. On the first load, interactive server rendering works. The page shows `Counter (Server)`.
4. Wait briefly so the WebAssembly assets have a chance to download.
5. Refresh the page.
6. The page breaks because `/_framework/resource-collection.*.js` loads with `401 Unauthorized`.
7. Go to the `Auth` page.
8. Sign in.
9. Go back to `Counter`.
10. Refresh the page again.
11. The page now works in WebAssembly mode and shows `Counter (WebAssembly)`.

## Verified locally

Verified in a browser session against the locally running app:

- Anonymous user:
  - `Counter` first loads with server interactivity.
  - After refresh, the page drops into the Blazor error state.
  - Browser console shows `Failed to fetch dynamically imported module: https://localhost:7112/_framework/resource-collection.9RAE4.js`.
  - `curl -k -I` against that asset returns `401`.
- Signed-in user:
  - After signing in on `/auth`, refreshing `Counter` succeeds.
  - The page shows `Counter (WebAssembly)`.
