# Changelog

## [0.1.1] - 2026-12-31

### Fixed

- Aligned Hierarchy guides with parent foldouts at every depth. The new Hierarchy uses the visible tree indentation, including when extra columns are enabled.
- Kept guides attached to the correct row when Unity reuses cells after scrolling or reopening a Hierarchy window.
- Corrected the one-pixel offset in the classic Hierarchy and Project trees at 150% display scaling.

### Verification

- Added screenshot-based checks for continuous vertical lines and branch endings, plus layout tests at five display scales.

## [0.1.0] - 2026-12-21

First standalone release of Unity Editor Plus for Unity 2022.3 and Unity 6.

### Added

- **Hierarchy** — Inspect individual components, including duplicates, from the row. Toggle GameObjects with Undo support. Keep scene icons visible when hiding object icons. Shortened names show their full text on hover.
- **Tree shortcuts** — Toggle a row with `E` or its entire branch with `Ctrl+E` (`Cmd+E` on macOS). Record a combination or type the key and select modifiers separately for Hierarchy and Project.
- **Project** — Color folders and add badges in lists, the folder tree and the grid. Configure tree guides, alternating rows and separators independently of Hierarchy.
- **Folder Styles** — Start with 30 rules. Match by name or folder identity, assign a texture and pass the style to subfolders.
- **Inspector** — Show the selected folder’s color and badge in its header, including locked inspectors.
- **Project Settings** — Enable each module separately, adjust shared colors and save settings under `ProjectSettings/EditorPlus/`.
- **Distribution** — Install the Git package in Package Manager or import the `.unitypackage` from GitHub Releases.

### Compatibility

- Tested on Windows with Unity 2022.3.62f3, 6000.0.70f1, 6000.3.24f1 and 6000.7.1f1.
- If upgrading from a development build, existing row keys are preserved. The branch modifier now defaults to Ctrl or Cmd. Select Alt in **Toggle Branch** to keep the earlier shortcut.
