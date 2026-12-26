# InventorSvgImport development rules

General development rules: [AI-Development-Playbook, development v1.1](https://github.com/as2400uz-oss/AI-Development-Playbook/blob/c3dc26bd7a33829c030f0523a53624e570b7fdac/rules/development.md) (available to authorized participants). The current project state and next steps are documented in [HANDOFF.md](HANDOFF.md). Installation and supported geometry are described in [README.md](README.md).

- English is the required language for repository documentation, source comments, user-facing messages, Git commit messages, issues, pull requests, and release notes.
- Target platform: Inventor 2026+, Windows x64, C#/.NET 8. Import directly into a 2D part sketch through the Inventor API.
- Preserve exact geometry: native lines, circles, ellipses, and arcs; fixed NURBS for Bézier curves; shared endpoints for consecutive curves. Do not replace curves with polylines without approval.
- Use a separate branch for substantial changes; do not modify an accepted version in main without approval. Assign a version to each iteration. Do not publish Autodesk binaries, user-provided SVG files, screenshots, or private information.
- Use the existing parser checks and targeted tests in Inventor. Distinguish observed results from assumptions. Do not repeat accepted checks without a reason or automatically install components on the user's production computer.
- Do not expand the task scope unnecessarily. Do not change Inventor's global security settings to load the add-in.
- Update HANDOFF after substantial changes to the project state; do not duplicate the general development rules in full in public documents.

## Build environment

- Download the version-matched Inventor Interop binaries from the [official Autodesk download page](https://www.autodesk.com/support/technical/article/caas/tsarticles/ts/1r0objlzvLJeSDzxNV8b87.html). Keep them outside the repository and release packages.
- On win-target, the local SDK binaries directory is `C:\Autodesk\SDK Binaries\`. Locate the required version of `Autodesk.Inventor.Interop.dll` there and pass its full path using the MSBuild property `-p:InventorInterop=<path-to-dll>`. Do not hardcode this machine-specific path in source code or build scripts.
- A full Inventor installation is needed for functional testing, not for compilation with the appropriate Interop binaries. Verify the actual build before reporting success.

## Release publication gate

Before publishing any release, inspect the actual final distribution package, including the contents of any nested archives and bundled dependencies. The release must not contain proprietary Autodesk libraries or SDK components, including `Autodesk.Inventor.Interop.dll`, other Autodesk DLLs or executables, SDK files, or embedded copies of proprietary Autodesk components.

- Keep Autodesk API references as build-time dependencies obtained from the official Autodesk Interop download or a licensed Inventor installation; do not redistribute those dependencies.
- Verify the final package against an explicit list of permitted release files. Review dependency and embedded-resource metadata where applicable; checking project settings alone is insufficient.
- Record the inspected package's filename, contents, SHA-256 checksum, and verification result. If the contents or provenance of any component cannot be verified, stop publication until the issue is resolved.
- Publish only after the release package passes this check.
