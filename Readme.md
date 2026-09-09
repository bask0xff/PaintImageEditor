# PaintImageEditor

A lightweight Windows Forms application for arranging formula/image components on a visual workspace and applying a custom median image filter.

The project is written in C# and targets **.NET Framework 4.7.2**. It uses `System.Drawing` for image manipulation and `Newtonsoft.Json` for project serialization.

## Donate
Bitcoin BTC : 1AqcSbBw1UDULszboqi8mq8jE7Kykwwncm

BTC TrustWallet: bc1qvlzld7nh7jnjmtvkgj4fn9wwvm98f9c07sc006

USDT TRC20 : THR5VLuZWn7z8iiXwJ1WK9Sg4E6Ae8qUmk

USDT ERC20 : 0x4b5fAF36e95918AD3e65bF9bd42E1FDEca93db2e

## Features

- Visual workspace based on Windows Forms.
- Predefined components:
  - `formula A`
  - `formula_B`
  - `sqrt(x)`
- Drag-and-drop creation of `ChartPicture` components.
- Mouse-based component movement.
- Resizing from four corners.
- Numeric editing of component X/Y coordinates.
- Image loading into a selected component.
- Image preview.
- JSON project save/load.
- Automatic copying of referenced images when saving a project.
- Custom median filter implementation using unsafe `Bitmap.LockBits`.
- Optional parallel row processing with `Parallel.For`.
- Processing of multiple median-filter radii.
- Processing-time measurement with `Stopwatch`.

## Screenshot

The repository currently does not contain a dedicated README screenshot, so no screenshot is included here.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Application language |
| Windows Forms | Desktop UI |
| .NET Framework 4.7.2 | Target runtime/framework |
| `System.Drawing` | Bitmap and GDI+ image processing |
| Newtonsoft.Json 13.x | Project serialization |
| `Parallel.For` | Parallel image-row processing |
| Unsafe C# | Direct pixel-buffer access |

The project file explicitly targets `.NET Framework 4.7.2`, enables unsafe code, and references `System.Drawing`, `System.Windows.Forms`, and Newtonsoft.Json. citeturn1view0

## Project Structure

```text
PaintImageEditor/
│
├── ChartPicture.cs
├── FastMedianFilterNaiveOptimized.cs
├── Form1.cs
├── Form1.Designer.cs
├── Form1.resx
├── Program.cs
├── App.config
├── PaintImageEditor.csproj
├── PaintImageEditor.sln
│
└── Properties/
    ├── AssemblyInfo.cs
    ├── Resources.resx
    ├── Resources.Designer.cs
    ├── Settings.settings
    └── Settings.Designer.cs
```

The repository currently contains seven commits and includes the files listed above. citeturn0view0

## Architecture

The application is centered around three main classes.

### `Program`

`Program.cs` contains the standard Windows Forms entry point. It enables visual styles, configures compatible text rendering, and starts `Form1`. citeturn2view4

### `Form1`

`Form1` is the main application window and coordinates:

- the component palette;
- the workspace;
- component selection;
- component movement;
- component resizing;
- image loading;
- project serialization;
- image processing;
- displaying processing results.

The form maintains a collection of `ChartPicture` objects representing components currently placed in the workspace. citeturn1view1

### `ChartPicture`

`ChartPicture` derives from `PictureBox` and adds serializable properties for:

- `X`
- `Y`
- `Width`
- `Height`
- `Formula`
- `ImagePath`

It is decorated with `[DataContract]`, while its project properties are marked with `[DataMember]`. citeturn2view0

## User Interface Workflow

### 1. Create a component

The component palette contains three predefined items:

```text
formula A
formula_B
sqrt(x)
```

A palette item can be dragged onto the main workspace.

A new `ChartPicture` is created with an initial size of `150 × 150` pixels and the selected formula name is assigned to it. citeturn1view1

### 2. Select a component

Clicking a `ChartPicture` makes it the current `selectedPicture`.

The current position and dimensions are copied into the editor state:

```text
CurrentX
CurrentY
CurrentWidth
CurrentHeight
```

The numeric controls are also updated. citeturn1view1

### 3. Move a component

A selected component can be moved with the mouse.

The mouse coordinates are combined with the component's original position to calculate its new X/Y coordinates.

### 4. Resize a component

Four resize modes are implemented:

```text
crmLeftTop
crmLeftBottom
crmRightTop
crmRightBottom
```

The application detects when the mouse is near a corner and changes the cursor to indicate the available resize direction.

Negative dimensions are prevented by clamping width and height to at least `1`. citeturn1view1

### 5. Edit coordinates

The UI provides numeric controls for the component's X and Y coordinates.

Changing these values directly updates the selected `ChartPicture`. citeturn1view1

## Formula Components

`ChartPicture` initially renders itself as a checkerboard-style placeholder when it does not have an associated image.

The `Redraw()` method creates a new `24bppRgb` bitmap, creates a `Graphics` object, and draws a `LargeCheckerBoard` hatch pattern. citeturn2view0

This means a newly created component can be visible even before an image is assigned.

## Image Loading

When an image is selected, the application:

1. Stores the source filename.
2. Creates a `Bitmap` from the file.
3. Creates an independent bitmap for the preview.
4. Creates another independent bitmap for the selected `ChartPicture`.
5. Releases the previous images.
6. Assigns the new images to the controls.
7. Stores only the source filename in `ImagePath`.

The use of independent bitmap instances is intentional: the preview and the workspace component should not own the same `Image` instance. citeturn2view2

## Project Persistence

Projects are serialized as JSON using Newtonsoft.Json.

The serialized collection is:

```csharp
List<ChartPicture>
```

The project stores component metadata such as:

- position;
- dimensions;
- formula;
- image filename;
- visibility/enabled state exposed by `ChartPicture`.

When a project is loaded, the application attempts to locate component images in the same directory as the JSON file. citeturn2view2

### Saving

When saving:

1. `chartPictures` is serialized to JSON.
2. The JSON is written to the selected file.
3. Component images are saved next to the JSON file when the referenced image does not already exist there. citeturn2view2

### Loading

When loading:

1. The JSON file is deserialized.
2. Each component's image path is resolved relative to the JSON file directory.
3. Existing images are loaded into independent `Bitmap` instances.
4. The workspace is rebuilt. citeturn2view2

## Median Filter

The repository contains a custom implementation named:

```text
FastMedianFilterNaiveOptimized
```

The filter operates directly on a `24bppRgb` bitmap using `Bitmap.LockBits`.

For every pixel it builds a square neighborhood, extracts the B, G, and R channel values, sorts them independently, and writes the median value back to the bitmap.

The implementation uses clamped coordinates at image borders. citeturn3view0

### Kernel size

The relationship between radius and kernel size is:

```text
kernel size = 2 × radius + 1
```

Examples:

| Radius | Kernel |
|---:|---:|
| 1 | 3 × 3 |
| 2 | 5 × 5 |
| 3 | 7 × 7 |
| 5 | 11 × 11 |
| 10 | 21 × 21 |
| 15 | 31 × 31 |

The main UI currently processes:

```csharp
int[] radii = { 1, 2, 3, 5 };
```

The filter class's standalone example supports a wider set:

```csharp
int[] radii = { 1, 2, 3, 5, 10, 15 };
```

citeturn2view3turn3view0

## Parallel Processing

The median filter can process image rows in parallel:

```csharp
Parallel.For(0, height, processRow);
```

Parallel processing is enabled by default through:

```csharp
useParallel = true
```

A sequential mode is also available by passing `false`. citeturn3view0

## Unsafe Pixel Processing

The filter uses:

```csharp
Bitmap.LockBits(...)
```

and obtains a pointer to the underlying pixel buffer.

The project therefore enables unsafe code in both Debug and Release configurations. citeturn1view0

The implementation assumes a `24bppRgb` bitmap and accesses pixels as BGR triplets:

```text
B = offset + 0
G = offset + 1
R = offset + 2
```

citeturn3view0

## Filter Processing Flow

The main form currently performs the following sequence:

```text
Input image
    │
    ├── Clone original
    │
    ├── radius = 1
    │      └── median filter
    │
    ├── radius = 2
    │      └── median filter
    │
    ├── radius = 3
    │      └── median filter
    │
    └── radius = 5
           └── median filter
                │
                ▼
        Display result in ChartPicture
```

The original image is loaded once and cloned for each radius. A stopwatch measures each filter execution. citeturn2view3

## Asynchronous Result Display

The image-processing handler is asynchronous.

After processing, the result is cloned before being transferred to the UI. If the selected control requires a UI-thread transition, `Invoke()` is used to update the control safely. citeturn2view3

This design prevents the bitmap being displayed by the UI from depending on the lifetime of the temporary bitmap used during filtering.

## Image Resource Management

The code explicitly disposes previous images when replacing them.

The update sequence is:

```text
Save old Image
      ↓
Assign new Image
      ↓
Dispose old Image
      ↓
Refresh control
```

This is particularly important because `System.Drawing` objects wrap native GDI+ resources.

## Current Limitations

The current repository is a small prototype rather than a complete general-purpose image editor.

### No undo/redo

There is no undo/redo system implemented in the current source.

### Limited component palette

Only three predefined formula names are currently created:

```text
formula A
formula_B
sqrt(x)
```

### Limited image processing controls

The main UI currently uses a fixed set of radii:

```text
1, 2, 3, 5
```

There is no UI control for selecting an arbitrary radius.

### Project images are external files

The JSON project does not embed image data.

Instead, it stores image-related information and the application expects the corresponding image files to be available relative to the project location.

### Selection drawing uses `CreateGraphics()`

The selection rectangle and resize handles are drawn directly using:

```csharp
panelWorkArea.CreateGraphics()
```

This is immediate-mode drawing and is not integrated into the panel's normal `Paint` event. As a result, selection graphics can be lost when the control is repainted or covered.

### Formula rendering is placeholder-based

`ChartPicture.Redraw()` currently creates a checkerboard bitmap when no image is assigned. The source does not contain a general formula renderer or mathematical expression parser. citeturn2view0

## Important Code-Quality Notes

The repository contains several areas that may be worth improving if the project is developed further.

### `Enabled` and `Visible` are hidden properties

`ChartPicture` declares:

```csharp
public new bool Enabled
public new bool Visible
```

These properties store values in private fields rather than forwarding them to the underlying `Control.Enabled` and `Control.Visible` properties.

Therefore, code such as:

```csharp
selectedPicture.Enabled = false;
```

changes the custom serialized state rather than necessarily changing the actual Windows Forms control state.

This behavior should be considered carefully before relying on `Enabled` or `Visible` for UI state. citeturn2view0

### Event handler registration

`DrawSelectionItems()` adds:

```csharp
selectedPicture.MouseLeave += SelectedPictureOnMouseLeave;
```

Each call can register another handler instance.

A cleaner design would register this event once when the component is created and remove it when the component is disposed.

### Filter handle management

The fallback path in `FastMedianFilterNaiveOptimized` allocates pinned `GCHandle` instances to obtain pointers to byte arrays. The cleanup code currently creates new handles before calling `Free()` rather than retaining and freeing the original handles.

This should be corrected before relying on the large-window fallback for production workloads. citeturn3view0

### Image format assumptions

The median filter explicitly locks the bitmap as:

```csharp
PixelFormat.Format24bppRgb
```

Therefore, the input bitmap format should be normalized to a compatible pixel format before calling the filter if arbitrary source formats need to be supported. citeturn3view0

## Building

### Requirements

The project requires:

- Windows
- Visual Studio or another build environment supporting classic `.NET Framework` projects
- .NET Framework 4.7.2 Developer/Targeting Pack
- Newtonsoft.Json 13.x

The project is a classic MSBuild `.csproj` rather than an SDK-style project. citeturn1view0

### Clone

```bash
git clone https://github.com/bask0xff/PaintImageEditor.git
cd PaintImageEditor
```

### Open the solution

Open:

```text
PaintImageEditor.sln
```

in Visual Studio.

### Build

Select either:

```text
Debug
```

or:

```text
Release
```

and build the solution.

The project is configured as a Windows executable (`WinExe`) and targets `.NET Framework 4.7.2`. citeturn1view0

## Running

After a successful build:

1. Start `PaintImageEditor.exe`.
2. Choose a component from the component palette.
3. Drag it into the workspace.
4. Select the component.
5. Load an image through the preview area.
6. Move or resize the component.
7. Run the median-filter operation if required.
8. Save the project as JSON.

## Development Notes

The application is currently structured as a traditional Windows Forms project:

```text
UI
 │
 ├── Form1
 │     ├── component management
 │     ├── project persistence
 │     ├── image loading
 │     └── processing orchestration
 │
 ├── ChartPicture
 │     └── visual component
 │
 └── FastMedianFilterNaiveOptimized
       └── low-level image processing
```

This separation is useful because the image-processing implementation is independent from most of the UI logic.

## Possible Future Improvements

Potential improvements based on the current architecture include:

- Move selection rendering into `Paint` events.
- Introduce proper model/view separation.
- Add undo/redo.
- Add more formula/component types.
- Add arbitrary filter-radius selection.
- Add filter progress reporting.
- Add cancellation support for large images.
- Normalize bitmap formats before filtering.
- Fix pinned `GCHandle` lifetime management.
- Avoid hiding base `Control.Enabled` and `Control.Visible`.
- Add automated tests for the median filter.
- Add benchmarks for different image sizes and kernel radii.
- Save processed images with explicit output-format handling.
- Embed project metadata and image resources into a dedicated project format.
- Add validation for missing or incompatible image files.

## License

No license file is currently present in the repository.

If this project is intended for public reuse, a license should be added explicitly.

## Repository

Source code:

https://github.com/bask0xff/PaintImageEditor

## Status

The repository currently appears to be an experimental/prototype Windows Forms image editor focused on component placement and custom median-filter processing.

The codebase is small enough to understand and extend, while the image-processing component provides a low-level `LockBits`/unsafe implementation suitable for experimentation with CPU-based filtering.
