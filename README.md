# Unity Editor Plus

[![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-222C36?logo=unity)](https://unity.com/) [![v0.1.1](https://img.shields.io/badge/release-v0.1.1-17796B)](https://github.com/zheliku/UnityEditorPlus/releases/tag/v0.1.1) [![MIT](https://img.shields.io/badge/license-MIT-426B9A)](LICENSE.md)

**English** · [简体中文](README.zh-CN.md)　|　[Changelog](Packages/com.zheliku.unity-editor-plus/CHANGELOG.md) · [Downloads](https://github.com/zheliku/UnityEditorPlus/releases)

Inspect a specific component from the Hierarchy, toggle a branch under the pointer, and recognize folders by color and badge in Project and Inspector. Unity Editor Plus runs entirely in the Editor. No scene setup is required.

![Opening the second Box Collider on Cargo A from the Hierarchy](Docs/Images/hierarchy.png)

[Install](#1-installation) · [Hierarchy](#2-hierarchy) · [Shortcuts](#3-shortcuts) · [Project](#4-project) · [Folder Styles](#5-folder-styles) · [Inspector](#6-inspector) · [Settings](#7-project-settings)

## 1. Installation

Requires Unity 2022.3 or later. Choose one installation method, then open **Edit → Project Settings → Editor Plus**.

### 1.1 Git via Package Manager (recommended)

1. Make sure Git is installed and open Unity’s **Package Manager**.
2. Click **+** and choose **Install package from git URL** or **Add package from git URL**, depending on the Unity version.
3. Paste the URL below and confirm. Look for **Unity Editor Plus** in the package list.

```text
https://github.com/zheliku/UnityEditorPlus.git?path=/Packages/com.zheliku.unity-editor-plus
```

The package ID is `com.zheliku.unity-editor-plus`. A fresh install uses the latest commit on the default branch (`main`). Unity [locks the installed commit](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-git.html#git-locks). To update, add the same URL again in Package Manager.

### 1.2 Unity asset package

1. Download [UnityEditorPlus-0.1.1.unitypackage](https://github.com/zheliku/UnityEditorPlus/releases/download/v0.1.1/UnityEditorPlus-0.1.1.unitypackage) from [GitHub Releases](https://github.com/zheliku/UnityEditorPlus/releases).
2. In Unity, choose **Assets → Import Package → Custom Package** and select the file.
3. Leave all items checked and click **Import**. The extension appears under `Assets/UnityEditorPlus`.

> Before switching formats, uninstall the Git package in Package Manager or remove the previous `Assets/UnityEditorPlus` folder. Keep `ProjectSettings/EditorPlus/` to retain your settings.

## 2. Hierarchy

### 2.1 Inspect components and toggle GameObjects

1. **Open a component.** Hover over an icon for its full type name. Click it to inspect that instance. In the first screenshot, Cargo A has two Box Colliders. The second one, outlined in blue, has **Is Trigger** enabled.
2. **Find hidden components.** **Icon Limit** reserves up to five slots by default, adjustable from 1 to 10. Click `…` in the icon strip for the full list when space runs out. Hover over a shortened object name to read it in full.
3. **Toggle a GameObject.** Use the **Active Toggle** checkbox at the end of the row. The change supports Undo.

| Cargo A active | Cargo A inactive |
| --- | --- |
| ![Cargo A with its checkbox selected](Docs/Images/hierarchy-active.png) | ![Cargo A dimmed with its checkbox cleared](Docs/Images/hierarchy-inactive.png) |

### 2.2 Customize the tree

In [Hierarchy settings](Docs/Images/hierarchy-settings.png), turn on **Hide Object Icons** to remove the icon before each GameObject name. Scene icons and component buttons stay visible. **Tree Lines** connect parents to children. **Row Separators** divide adjacent rows. The new Hierarchy keeps Unity’s alternating backgrounds by default. **Tint Native Stripes** adds your chosen color to the darker rows.

| Component icons in a narrow window | Object icons hidden, separators on |
| --- | --- |
| ![Four icons remain beside the shortened crane name](Docs/Images/hierarchy-long-name.png) | ![Scene icon preserved with object names aligned to the left](Docs/Images/hierarchy-guides.png) |

### 2.3 Deep trees and extra columns

Expand **Row C → Turbine C1 → Rotor C1**. Follow the leftmost guide down to see that Turbine C2 is a sibling of Turbine C1. The guides stay under their parent arrows when you expand the blades or show the Active, Static, Tag and Layer columns.

![Expanded blades, hub and neighboring turbines in Wind Array](Docs/Images/hierarchy-wind.png)

## 3. Shortcuts

Hover over a parent object or folder. When there’s no expandable row under the pointer, the selected row is used. Press the same shortcut again to collapse. In a two-column Project window, use the tree on the left.

| `E` · Toggle one level | `Ctrl+E` · Toggle this branch |
| --- | --- |
| ![Flight Deck expands and Pilot stays closed](Docs/Images/shortcut-row.png) | ![Flight Deck and Pilot expand to reveal Camera](Docs/Images/shortcut-branch.png) |
| Only Flight Deck changes. Pilot keeps its previous state. | Toggle all descendants of Flight Deck. Other branches stay as they were. Use `Cmd+E` on macOS. |

### 3.1 Change the binding

Open **Shortcuts** on the **Hierarchy** or **Project** settings page. Each window has its own binding. Both commands share one key.

1. **Type a key.** Enter `K`, `F8` or `Space` in **Toggle Row** and press Enter. Choose the combination in **Toggle Branch**. This works even when you can’t record the combination.
2. **Record a key.** Click **Record**. Press a single key to keep the current modifiers or a combination to change both settings. During recording, `Esc` cancels and `Backspace` or `Delete` clears both commands.
3. **Check for conflicts.** If the branch combination appears in Unity’s shortcut profile, the matching command is shown. If another tool intercepts the shortcut, select a different combination or disable **Enable Shortcuts** for that window.

| Custom key and modifiers | Existing Unity binding |
| --- | --- |
| ![K and Ctrl+Alt+K](Docs/Images/shortcut-binding.png) | ![Unity lists Alt+E for the Shader Graph Split node](Docs/Images/shortcut-conflict.png) |

## 4. Project

Folder colors and badges appear in the tree, list and grid. Toggle **Folder Colors** and **Folder Icons** independently. The Project tree has its own controls for tree lines, alternating rows and separators.

![Folder colors and badges in the Project grid](Docs/Images/project.png)

## 5. Folder Styles

Open **Editor Plus → Folder Styles**. Edit any of the 30 built-in rules or scroll to the [end of the list](Docs/Images/folder-actions.png) and click **Add Folder Rule**.

1. **Name** matches every folder with that name, ignoring case. One `Scripts` rule covers all your scripts folders.
2. **Folder** targets one directory. Drag it into the field. The rule follows that folder when you rename or move it.
3. **Icon and Subfolders** appear when you expand a rule. Pick a texture or enable inheritance. Click the color swatch to change the tint or **−** to delete the rule.

![A name rule for Scripts and a folder rule for one Materials directory](Docs/Images/folders.png)

An exact folder match takes priority over a name match. If neither applies, the closest ancestor with **Subfolders** enabled supplies the style. Ties go to the first matching rule. Below, `Navigation` inherits from `Scripts` while `UI` keeps its own badge.

| Default rules | Inheritance on Scripts | Row separators enabled |
| --- | --- | --- |
| ![Navigation has the default folder icon](Docs/Images/project-list.png) | ![Navigation inherits the green code badge](Docs/Images/project-inherit.png) | ![Horizontal separators in the Project tree](Docs/Images/project-guides.png) |

## 6. Inspector

Select one folder to see its style in the Inspector header. A locked Inspector keeps the style of the folder it displays. You can enable colors and badges separately, even with the Project module off.

| Color only | Badge only | Both |
| --- | --- | --- |
| ![Green Scripts folder](Docs/Images/inspector-color.png) | ![Scripts code badge](Docs/Images/inspector-badge.png) | ![Green folder with the code badge](Docs/Images/inspector-scripts.png) |

## 7. Project settings

Use the [Editor Plus overview](Docs/Images/home.png) to switch modules on or off and change shared colors for guides, stripes and separators. Changes apply immediately and support Undo. Commit `ProjectSettings/EditorPlus/` to share them with your team.

### 7.1 Examples and compatibility

The repository includes three scenes in `Assets/EditorPlus Demos/Scenes`. Open the repository root in Unity 6000.7.1f1 to explore them. Both installation methods leave the demo scenes out of your project.

![Beacon Island, Cargo Terminal and Wind Array](Docs/Images/demos.png)

Tested on Windows with Unity 2022.3, 6.0, 6.3 and 6.7. Intermediate releases received code and API review only.

[Validation (中文)](Docs/Validation.zh-CN.md) · [Architecture (中文)](Docs/ImplementationPlan.zh-CN.md) · [MGF migration (中文)](Docs/Validation.zh-CN.md#迁移旧配置) · [MIT license](LICENSE.md)
