# 20-13 – Enforce the layering

Last part of workstream 20.

1. Make the architecture test from 20-01 strict: the allow-list must be empty. The test fails
   when any type in `YAF.Pages`, `YAF.Core.Controllers` or the view components calls
   `IServiceLocator.GetRepository<T>`, `IDbAccess`, or the `IRepository<T>` extension methods.
   Use a Roslyn-based check (`Microsoft.CodeAnalysis.CSharp` in the test project) on the
   source files rather than IL scanning, because the extension methods are static calls.
2. Remove the old non-actor overloads that 20-08 kept for compatibility.
3. Document the service catalogue in `docs/refactor-plan/services-catalogue.md`: each
   interface, what it is for, and an example call from a custom page. This becomes developer
   documentation for custom pages.
4. Publish `YAFNET.Types` with the service interfaces as the **public API** for custom page
   assemblies. Mark internals `internal` where they leaked.
