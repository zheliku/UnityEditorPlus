# Unity Editor Plus

[![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-222C36?logo=unity)](https://unity.com/) [![v0.1.1](https://img.shields.io/badge/release-v0.1.1-17796B)](https://github.com/zheliku/UnityEditorPlus/releases/tag/v0.1.1) [![MIT](https://img.shields.io/badge/license-MIT-426B9A)](LICENSE.md)

[English](README.md) · **简体中文**　|　[版本记录](Packages/com.zheliku.unity-editor-plus/CHANGELOG.md) · [下载](https://github.com/zheliku/UnityEditorPlus/releases)

在 Hierarchy 里直接查看组件、开关物体，用同一组快捷键展开场景和资源目录，再用颜色与角标区分 Project 和 Inspector 里的文件夹。插件只在编辑器中运行，无需在场景中挂载脚本。

![在 Hierarchy 中打开 Cargo A 的第二个 Box Collider](Docs/Images/hierarchy.png)

[安装](#1-安装) · [Hierarchy](#2-hierarchy) · [快捷键](#3-快捷键) · [Project](#4-project) · [文件夹规则](#5-文件夹规则) · [Inspector](#6-inspector) · [项目设置](#7-项目设置)

## 1. 安装

支持 Unity 2022.3 及以上版本。以下两种方式任选一种。安装后打开 **Edit → Project Settings → Editor Plus**。

### 1.1 Git 安装（推荐）

1. 确认本机已安装 Git，然后打开 Unity 的 **Package Manager**。
2. 点击 **+**，选择 **Install package from git URL**。部分版本显示为 **Add package from git URL**。
3. 粘贴以下地址并确认。安装完成后，包列表中会出现 **Unity Editor Plus**。

```text
https://github.com/zheliku/UnityEditorPlus.git?path=/Packages/com.zheliku.unity-editor-plus
```

包名为 `com.zheliku.unity-editor-plus`。首次安装会获取默认分支 `main` 的最新提交。Unity 会[锁定已安装的提交](https://docs.unity3d.com/2022.3/Documentation/Manual/upm-git.html#git-locks)。更新时，在 Package Manager 里重新添加上面的地址即可。

### 1.2 导入 Unity 资源包

1. 从 [GitHub Releases](https://github.com/zheliku/UnityEditorPlus/releases) 下载 [UnityEditorPlus-0.1.1.unitypackage](https://github.com/zheliku/UnityEditorPlus/releases/download/v0.1.1/UnityEditorPlus-0.1.1.unitypackage)。
2. 在 Unity 中选择 **Assets → Import Package → Custom Package**，选中下载的文件。
3. 保留全部勾选项，点击 **Import**。插件位于 `Assets/UnityEditorPlus`。

> 切换安装方式前，先在 Package Manager 中移除 Git 包，或移除原有的 `Assets/UnityEditorPlus`。保留 `ProjectSettings/EditorPlus/` 即可沿用项目配置。

## 2. Hierarchy

### 2.1 查看组件与开关物体

1. **查看组件**　悬停在行末图标上查看完整类型名，单击打开对应实例。首图中的 Cargo A 挂了两个 Box Collider，蓝框标出第二个，右侧可以看到它勾选了 **Is Trigger**。
2. **查看完整列表**　**Icon Limit** 默认显示 5 个位置，可设为 1 至 10。组件超过上限或行宽不足时，点图标区的 `…` 打开全部组件。长名称会缩短，悬停可查看全名。
3. **开关物体**　勾选或取消行末的 **Active Toggle** 即可改变物体的激活状态，支持撤销。

| Cargo A 启用 | Cargo A 停用 |
| --- | --- |
| ![Cargo A 处于启用状态](Docs/Images/hierarchy-active.png) | ![勾选框清空，Cargo A 变灰](Docs/Images/hierarchy-inactive.png) |

### 2.2 调整层级显示

在 [Hierarchy 设置](Docs/Images/hierarchy-settings.png) 中打开 **Hide Object Icons**，可隐藏物体名称前的图标，保留场景图标和行末组件。**Tree Lines** 显示父子连接线，**Row Separators** 显示行间分隔线。新版 Hierarchy 保留原生斑马纹，**Tint Native Stripes** 可为深色行叠加自定义颜色。

| 窄窗口中的组件 | 隐藏物体图标并开启分隔线 |
| --- | --- |
| ![起重机名称缩短，四个组件仍然可用](Docs/Images/hierarchy-long-name.png) | ![场景图标保留，物体名向左对齐](Docs/Images/hierarchy-guides.png) |

### 2.3 多层级与多列

展开 **Row C → Turbine C1 → Rotor C1**。沿着最左边的竖线向下看，Turbine C2 与 Turbine C1 同级。展开叶片或增加 Active、Static、Tag 和 Layer 列时，竖线仍对齐父节点的箭头。

![风力发电场中展开的叶片、轮毂和相邻风机](Docs/Images/hierarchy-wind.png)

## 3. 快捷键

把鼠标移到父物体或文件夹上。指针下没有可展开的节点时，使用当前选中项。再按一次相同快捷键即可折叠。Project 双列布局下操作左侧目录树。

| `E`　切换一层 | `Ctrl+E`　切换当前分支 |
| --- | --- |
| ![只展开 Flight Deck，Pilot 保持折叠](Docs/Images/shortcut-row.png) | ![展开 Flight Deck 及 Pilot，显示 Camera](Docs/Images/shortcut-branch.png) |
| 只改变 Flight Deck，Pilot 保留原来的展开状态。 | 同时切换所有子级，其他分支保持原状。macOS 使用 `Cmd+E`。 |

### 3.1 更换按键

在 **Hierarchy** 或 **Project → Shortcuts** 中分别配置。两个命令共用一个主键。

1. **手动设置**　在 **Toggle Row** 输入 `K`、`F8` 或 `Space`，按回车确认。在 **Toggle Branch** 下拉列表选择组合，整个过程无需按出组合键。
2. **录制**　点击 **Record** 后按单键可保留当前修饰键，按组合键可同时修改两项。录制时按 `Esc` 取消，按 `Backspace` 或 `Delete` 清空。
3. **处理冲突**　分支组合被 Unity 的其他命令使用时，页面会显示命令名。若快捷键被系统或插件截获，可改用其他组合，或关闭该窗口的 **Enable Shortcuts**。

| 自定义主键与组合 | Unity 已注册相同组合 |
| --- | --- |
| ![K 与 Ctrl+Alt+K](Docs/Images/shortcut-binding.png) | ![Alt+E 同时用于 Shader Graph 的 Split 命令](Docs/Images/shortcut-conflict.png) |

## 4. Project

文件夹颜色和角标同时用于目录树、列表和网格。**Folder Colors** 和 **Folder Icons** 可以分别关闭。目录树的连接线、隔行底色和分隔线与 Hierarchy 分开设置。

![Project 网格中的文件夹颜色与角标](Docs/Images/project.png)

## 5. 文件夹规则

打开 **Editor Plus → Folder Styles**。内置 30 条规则，可直接修改，也可以滚动到[列表底部](Docs/Images/folder-actions.png)点击 **Add Folder Rule**。

1. **Name**　按名称匹配，不区分大小写。输入 `Scripts` 可匹配项目中所有同名文件夹。
2. **Folder**　拖入一个具体目录。即使目录移动或改名，规则仍会跟随它。
3. **Icon / Subfolders**　点击左侧箭头展开规则，选择图标或开启子目录继承。点击色块调整颜色，点击 **−** 删除规则。

![按名称设置 Scripts，并为指定的 Materials 目录单独配色](Docs/Images/folders.png)

同一目录优先采用 **Folder**，再匹配 **Name**，均未命中才向上查找最近的可继承规则。同条件下取列表中第一条。下面的 `Navigation` 继承了 `Scripts` 的样式，`UI` 则沿用自己的规则。

| 默认规则 | Scripts 开启继承 | 同时开启行分隔线 |
| --- | --- | --- |
| ![Navigation 为普通文件夹](Docs/Images/project-list.png) | ![Navigation 继承绿色和代码角标](Docs/Images/project-inherit.png) | ![目录树增加水平分隔线](Docs/Images/project-guides.png) |

## 6. Inspector

单选文件夹时，Inspector 标题会使用同一套规则。锁定 Inspector 后，标题跟随锁定的目录。颜色与角标可单独设置，关闭 Project 增强也能继续使用。

| 仅颜色 | 仅角标 | 颜色和角标 |
| --- | --- | --- |
| ![绿色 Scripts 文件夹](Docs/Images/inspector-color.png) | ![Scripts 代码角标](Docs/Images/inspector-badge.png) | ![绿色文件夹带代码角标](Docs/Images/inspector-scripts.png) |

## 7. 项目设置

在 [Editor Plus 首页](Docs/Images/home.png) 独立开关三个模块，调整共享树线、隔行底色和分隔线颜色。设置即时生效，支持撤销。将 `ProjectSettings/EditorPlus/` 提交到版本库即可与团队共享。

### 7.1 示例与兼容性

仓库中的 `Assets/EditorPlus Demos/Scenes` 包含三个示例场景。需要查看示例时，用 Unity 6000.7.1f1 打开仓库根目录，双击场景文件。两种安装包均不包含示例场景。

![灯塔岛、货运码头和风力发电场](Docs/Images/demos.png)

Windows 编辑器实测版本为 2022.3、6.0、6.3 和 6.7。其他中间版本仅核对代码和 API。

[测试记录](Docs/Validation.zh-CN.md) · [架构说明](Docs/ImplementationPlan.zh-CN.md) · [迁移旧版 MGF 设置](Docs/Validation.zh-CN.md#迁移旧配置) · [MIT 许可证](LICENSE.md)
