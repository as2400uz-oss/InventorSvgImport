# InventorSvgImport — 0.1.0

Purpose: import SVG directly into an active planar sketch in an Autodesk Inventor 2026+ part.
Written in C# for .NET 8 and x64, using the Inventor COM API directly. No external libraries are required.
First working version: the user confirmed that the add-in loads, imports geometry, scales it, and extrudes a complex profile in Inventor 2026. Support for later versions is intended but has not yet been verified.

## Usage

1. Open or create an IPT file and start editing a 2D sketch.
2. Select Sketch → SVG → Import SVG.
3. Choose a local SVG file. Set the scale percentage in the dialog (100% by default) and review the physical dimensions of the page.
4. Click Import. Geometry is created in a single transaction that can be undone.

SVG files without physical units are interpreted at 96 dpi (1 px = 25.4/96 mm).
Physical SVG units are respected. Scaling is uniform along X and Y; Inventor coordinates are expressed in centimeters.
The SVG origin corresponds to the sketch origin, and the Y axis is reversed. The dimensions shown in the dialog refer to the SVG viewport, not the actual bounding box of the curves.

## Geometry

- line, polyline, polygon, rect (including rounded corners), circle, ellipse.
- path: M/L/H/V/C/S/Q/T/A/Z, uppercase and lowercase commands, repeated arguments.
- Lines, circles, ellipses, and arcs are created as their corresponding native Inventor entities. Cubic Bézier curves are represented by fixed NURBS (order 4); quadratic Bézier curves are elevated to cubic without changing their shape.
- Matrices, nested groups, translation, rotation, scaling, skew, viewBox, preserveAspectRatio=meet/none.
- Consecutive curves share SketchPoint endpoints. An explicit Z command connects the last and first nodes. Independent contours are not joined arbitrarily.
- If creating any curve fails, the importer attempts to roll back the entire transaction.

Limitations in 0.1.0: only active part sketches (IPT) are supported. SVG text, images, use/symbol, nested viewports, masks, clipping, CSS stylesheets, percentage lengths, strokes as outlined areas, SVG filters, and animation are not supported. Shapes are imported as geometry; fills, stroke widths, colors, and visual effects are not transferred. Unsupported elements are skipped with a warning, and some ambiguous or invalid inputs are rejected. Source geometry may contain self-intersections or open contours; no geometry repair or automatic solid creation is performed. A fixed spline is a native Inventor entity, but its editing behavior differs from that of a control-point spline.

## Build and installation for testing

The x64 .NET 8 SDK and version-matched Inventor Interop binaries are required for compilation. Inventor 2026 (or later) is required for functional testing. Visual Studio is not required.
Run the following in PowerShell from the extracted project directory:

```powershell
dotnet --list-sdks
.\build.ps1
```

If Inventor is installed in a non-standard location, use the `-InventorRoot` parameter to specify its installation directory; `-InventorYear 2027` selects a different version. After a successful build, close Inventor and run:

```powershell
.\build.ps1 -Install
```

Installation copies the built files to the dedicated directory `%APPDATA%\Autodesk\ApplicationPlugins\InventorSvgImport`. Administrator privileges are not required.

On first launch, open the Add-In Manager and select **SVG Sketch Import**. If Inventor has blocked this specific add-in, verify the origin of its files before unblocking it, allow it to load, and enable automatic loading. An entry in the Add-In Manager alone does not mean that the DLL has loaded successfully. Open a part, enter a 2D sketch, and check for the SVG panel on the Sketch tab. There is no need to change global security settings.

To uninstall, close Inventor and remove the directory specified above.

### Build without Inventor installed

Download the appropriate Interop binaries from the [official Autodesk download page](https://www.autodesk.com/support/technical/article/caas/tsarticles/ts/1r0objlzvLJeSDzxNV8b87.html). Extract them outside the repository and specify the full path to the DLL:

```powershell
dotnet build .\src\InventorSvgImport.csproj -c Release -o .\out "-p:InventorInterop=C:\SDK\Autodesk.Inventor.Interop.dll"
```

Adjust the example path to your local installation. Do not redistribute Autodesk binaries with the add-in. Compilation without Inventor installed still requires verification; functional testing requires Inventor.

## Acceptance testing

**Parser checks** do not require Inventor, but require the .NET 8 SDK:
```powershell
dotnet run --project checks/Checks.csproj -- samples/primitives.svg
```
The test project runs independently of Inventor. An optional additional argument is intended for a local reference SVG containing a single closed contour made up of 20 cubic Bézier curves; private materials are not included in the repository.

**Testing in Inventor**:
- Open a new IPT file, create an XY sketch, and import samples/primitives.svg at 100%.
- Check the page dimensions of 100 × 80 mm, the first circle's radius of 8 mm, and the curve types. Closed shapes should support extrusion, while the open polyline should remain open.
- Import your own complex SVG containing a closed Bézier contour. Verify profile selection and a trial extrusion.
- Repeat at 50%: linear dimensions should be halved. Undo should remove the entire import.
- If the command fails to load or an import fails, retain the complete error message for the next iteration.

Actual acceptance results and remaining checks are recorded in [HANDOFF.md](HANDOFF.md).

## License

[MIT](LICENSE). Inventor and its SDK are not included in the repository and are distributed under Autodesk's terms.

## API documentation

- https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/CreatingAnAddIn_Overview.htm
- https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/PortToNetCore_Overview.htm
- https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/TransientGeometry_CreateBSplineCurve2d.htm
- https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/SketchFixedSplines_Add.htm
- https://help.autodesk.com/cloudhelp/2026/ENU/Inventor-API/files/SketchEllipticalArcs_Add.htm
