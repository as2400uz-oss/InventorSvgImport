# InventorSvgImport — current project handoff

Date: 2026-12-26. Baseline version 0.1.0, initially published on main. The source matches the accepted prototype; the initial publication adds documentation and an MIT license.

## Accepted decisions

- Inventor 2026+, .NET 8/x64, direct import into a 2D sketch without DXF conversion or external dependencies.
- Lines, circles, arcs, and ellipses are native entities; cubic Bézier curves are fixed NURBS. Quadratic Bézier curves are elevated to cubic.
- Import scale: 100% by default, 96 dpi for SVG files without physical units; the user can change the percentage. Geometry is created in a single transaction.
- During the first test, the SVG panel was missing because Inventor had blocked the add-in. After unblocking this specific add-in, the command worked. Re-registering the ribbon panel was unnecessary.
- User-provided source materials and screenshots are not published. The synthetic samples/primitives.svg fixture is included.

## Real-world acceptance testing

Inventor 2026, user testing on 2026-12-26.

| Check | Result |
| --- | --- |
| Add-in loading and Import SVG button | PASS after unblocking the add-in |
| Import of synthetic primitives | PASS: lines, circles, ellipses, arcs, Bézier curves |
| Reference dimensions | PASS: checked against SVG dimensions using a screenshot |
| Scale adjustment | PASS, confirmed by the user |
| Complex closed contour made up of 20 cubic Bézier curves | PASS: visually correct import and extrusion |
| Extrusion of each of the five closed primitives | Not tested individually |
| Ctrl+Z (single undo step) | Not tested |
| Numerical NURBS error | Not measured separately |
| Standalone checks/Checks.csproj | Not run in the development environment: .NET SDK was unavailable |
| Inventor 2027 and later versions | Not tested |

The user built and functionally tested the add-in in Inventor 2026. The source code has not changed since acceptance. Do not claim that every scenario or every Inventor version has been tested.

## Next steps

The baseline version was accepted for publication. For a new requirement or defect, start a separate branch from the current commit SHA. During the next functional acceptance test, if relevant to the task, verify the remaining scenarios (extrusion of five profiles and Undo). Do not repeat already confirmed import and scaling tests without a reason.

Build instructions, limitations, and verification commands are available in the README.
