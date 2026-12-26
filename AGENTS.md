# InventorSvgImport development rules

General development rules: [AI-Development-Playbook, development v1.1](https://github.com/as2400uz-oss/AI-Development-Playbook/blob/c3dc26bd7a33829c030f0523a53624e570b7fdac/rules/development.md) (available to authorized participants). The current project state and next steps are documented in [HANDOFF.md](HANDOFF.md). Installation and supported geometry are described in [README.md](README.md).

- Target platform: Inventor 2026+, Windows x64, C#/.NET 8. Import directly into a 2D part sketch through the Inventor API.
- Preserve exact geometry: native lines, circles, ellipses, and arcs; fixed NURBS for Bézier curves; shared endpoints for consecutive curves. Do not replace curves with polylines without approval.
- Use a separate branch for substantial changes; do not modify an accepted version in main without approval. Assign a version to each iteration. Do not publish Autodesk binaries, user-provided SVG files, screenshots, or private information.
- Use the existing parser checks and targeted tests in Inventor. Distinguish observed results from assumptions. Do not repeat accepted checks without a reason or automatically install components on the user's production computer.
- Do not expand the task scope unnecessarily. Do not change Inventor's global security settings to load the add-in.
- Update HANDOFF after substantial changes to the project state; do not duplicate the general development rules in full in public documents.
