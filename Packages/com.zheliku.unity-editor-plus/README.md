# Unity Editor Plus

Inspect components in the Hierarchy, toggle a branch under the pointer and style folders across Project and Inspector. Requires Unity 2022.3 or later. All scripts run in the Editor.

[Guide and screenshots](https://github.com/zheliku/UnityEditorPlus#readme) · [简体中文](https://github.com/zheliku/UnityEditorPlus/blob/main/README.zh-CN.md) · [Releases](https://github.com/zheliku/UnityEditorPlus/releases) · [Changelog](CHANGELOG.md)

## Getting started

1. Open **Edit → Project Settings → Editor Plus** to enable or disable each module.
2. In **Hierarchy**, click a component icon to open its properties. Use the checkbox to toggle a GameObject.
3. In **Hierarchy** or **Project**, hover over a parent or select one. Press `E` for one level or `Ctrl+E` (`Cmd+E` on macOS) for its branch. Change the bindings under **Shortcuts** on either page.
4. In **Folder Styles**, choose **Name** for all matching folders or **Folder** for a specific directory. Expand the rule to change its icon or enable **Subfolders**.
5. In **Project** and **Inspector**, switch folder colors and icons on or off independently.

Commit `ProjectSettings/EditorPlus/` to share settings. Keep only one installation in a project. Remove the UPM dependency or `Assets/UnityEditorPlus` before switching formats.
