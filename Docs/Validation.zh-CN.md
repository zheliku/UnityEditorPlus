# Unity Editor Plus 验收记录

2026-12-31 · Windows · Unity EditMode · 图形设备启用

## 0.1.1 · Hierarchy 与 Project 树线

| Unity | EditMode | 树线绘制 100 次中位数 | 预热后 GC.Alloc |
| --- | ---: | ---: | ---: |
| 2022.3.62f3 | 56/56 | 0.79 ms | 0 |
| 6000.0.85f2 | 56/56 | 0.83 ms | 0 |
| 6000.3.31f1 | 56/56 | 1.15 ms | 0 |
| 6000.7.1f1 | 61/61 | 1.19 ms | 0 |

1. 共 229 项通过。按版本串行执行，6.3 使用 Test-6.3 副本和本机已安装的补丁版。性能项只计树线绘制。实拍环境为 150% 缩放，另用布局测试覆盖 100%、125%、150%、175%、200% 和最多 12 层嵌套。
2. 在 `03 Wind Array` 展开 Row C、Turbine C1、Rotor C1 与三个叶片。多列模式下，修复前同一条主竖线落在第 98、95、92、89 个像素位置，修复后稳定在第 100 列。检查了滚动、窗口重开、图标隐藏和末级折线收尾。回归测试用高对比度线色读取真实窗口像素，核对连续竖线的长度。
3. 传统窗口和 Project 共用校正后的箭头中心。新版窗口按实际列宽检查组件位置。对照图仅裁切、拼接并标注版本，树线由 Unity 实际渲染。

[6.7 修复前后](Images/hierarchy-alignment.png) · [四版传统 Hierarchy](Images/hierarchy-versions.png) · [多列实拍](Images/hierarchy-wind.png)

## 安装与发布

- 主安装方式为 Git URL，只指定 UPM 子目录，首次安装取默认分支的最新提交。另一种方式使用 [GitHub Releases](https://github.com/zheliku/UnityEditorPlus/releases) 提供的 Unity 资源包。Git 入口跟随默认分支，资源包对应发行标签。两种安装使用相同资源 GUID。安装时二选一。
- `.unitypackage` 导入到 `Assets/UnityEditorPlus`。包含 Editor、内置图标、包内说明、变更记录和许可证。测试代码、演示场景和用户配置不随资源包分发。资源包导入测试单独加入同版本测试程序集，先核对导入目录中的文件、内容和 GUID，再运行 EditMode。
- 发布工具分别检查版本号和安装地址。清单、设置页、更新日志与发行标签必须匹配，中英文 README 使用不带版本的 Git URL。由 [Unity package 工作流](../.github/workflows/release.yml) 在拉取请求和主分支推送时执行 Python 测试与打包检查。推送匹配的 `vX.Y.Z` 标签后，发布任务会生成资源包并从对应版本的更新日志生成说明。Unity 编辑器测试在本机单独执行。
- [v0.1.0 发布任务](https://github.com/zheliku/UnityEditorPlus/actions/runs/50777928391) 的校验和发布均成功。下载 [GitHub Release](https://github.com/zheliku/UnityEditorPlus/releases/tag/v0.1.0) 附件后核对了归档内的 228 个条目，解包内容与本机构建一致。四个工程均用 Unity 导入该附件，逐一验证 81 个 GUID 和所有文件内容。以下列出发布时的测试结果。
- 本次原始截图、导入记录和测试 XML 保存在本机 `Library/EditorPlus/GitRelease/`。测试结束后还原测试工程清单、锁文件及原有设置。

| Unity | Git 发行提交 `ade09f8` | Release 资源包 |
| --- | ---: | ---: |
| 2022.3.62f3 | 50/50 | 50/50 |
| 6000.0.70f1 | 50/50 | 50/50 |
| 6000.3.24f1 | 50/50 | 50/50 |
| 6000.7.1f1 | 54/54 | 54/54 |

## 可配置的分支组合与长名称

| Unity | 独立源码 | MGF 快照共存 | 快捷键表条数 | E | Ctrl+E | 排除 Alt+E | 传统长名称行 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 2022.3.62f3 | 50/50 | 50/50 | 729 | 0.84 ms | 0.88 ms | 0.91 ms | 4.93 ms |
| 6000.0.70f1 | 50/50 | 50/50 | 830 | 1.38 ms | 1.46 ms | 1.45 ms | 5.62 ms |
| 6000.3.24f1 | 50/50 | 50/50 | 845 | 1.30 ms | 1.32 ms | 1.28 ms | 6.75 ms |
| 6000.7.1f1 | 54/54 | 54/54 | 870 | 1.25 ms | 1.29 ms | 1.26 ms | 7.49 ms |

各版本按顺序在对应 Test 工程运行。独立源码、安装包、MGF 快照共存三轮各 204 项通过，均无跳过。安装包每版的通过数与源码列相同。四版都核对了实际安装的 166 个文件，6.0 和 6.3 的包清单另有 Unity 自动写入的 `_fingerprint`。四个工程的清单、锁文件和原有 Editor Plus 设置均已逐字节核对恢复。6.7 共存日志有 MGF 自身的静态字段分析警告。

### 组合键与改键

- 在四个 Test 工程的 `Default copy` 配置中读取 Unity 注册的全部绑定。6.0、6.3、6.7 的 Shader Graph 将 `Alt+E` 用于添加 Split 节点。2022.3 未发现这个绑定。四版均有旋转工具等使用单键 `E`，具体响应取决于窗口上下文。
- `Ctrl+E`、`Ctrl+Alt+E` 和 `Alt+Shift+E` 在上述四份表里均未被占用。用编辑器键盘事件逐一验证了传统 Hierarchy、Project 单列和双列，以及 6.7 新版 Hierarchy 的目标分支展开和折叠。选用按键最少的 `Ctrl+E`。重合提示只查询当前组合，无法排查系统热键或未在 Unity 注册的扩展。
- 在设置控件中验证单键及组合录制、手输 `f8` 后回车、写入、撤销、取消、清空、重置与无效键过滤。另用临时夹具，Hierarchy 录制 `Ctrl+Alt+F8` 后手输 `k`，Project 录制 `Alt+Shift+J`。退出并重新启动四版编辑器，实测 `K`、`Ctrl+Alt+K`、`J`、`Alt+Shift+J` 生效，旧主键失效。每个版本写入、重启各通过 1 项。测试发送的是编辑器事件，未覆盖物理键盘、输入法、系统拦截或 macOS。
- 中间版未运行编辑器。核对代码分支及 [6.1](https://docs.unity3d.com/6000.1/Documentation/ScriptReference/ShortcutManagement.IShortcutManager.html)、[6.2](https://docs.unity3d.com/6000.2/Documentation/ScriptReference/ShortcutManagement.IShortcutManager.html)、[6.4](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/ShortcutManagement.IShortcutManager.html) 的快捷键查询和通知，以及 [6.5](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/uielements/textelement/iselided)、[6.6](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/uielements/textelement/iselided) 的原生文字省略状态。

### 长名称与性能

- 传统树观察宽度 265、300、320 和 520 的中英文行、选中背景及隐藏前图标的效果，点击长名称旁的激活开关和第二个同类型组件，检查撤销及目标实例。新版树在 240、320、520 宽度检查文字和图标边界、全名提示与行开关。列宽极小时 Unity 仍可能出现原生横向滚动条。
- 四版传统树隐藏物体图标前后的场景标题截图逐像素一致，原生 Audio 设置页切换前后也一致。[设置截图](Images/hierarchy-settings.png) · [组合设置](Images/shortcut-binding.png) · [长名称示例](Images/hierarchy-long-name.png)
- 表中三类按键分别测量 10,000 次匹配。长名称列测量 100 次传统树物体行回调，包含文字截断、背景、组件图标和溢出按钮。均取独立源码 7 轮中位数，预热后的各项测量均为 0 次 GC.Alloc。首次建缓存、窗口缩放后的排版、系统快捷键查询及实际展开树不在该测量范围内。
- 本机记录位于 `Library/EditorPlus/ShortcutLayout/`，包括 `map`、`save`、`restart`、`final`、`mgf` 和 `package`。

## 历史记录 · 单键改绑与场景图标

| 本机版本 | 独立源码 | 本地安装包 | MGF 快照共存 | 主键匹配 | Alt 组合 | 排除 Ctrl 组合 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 2022.3.62f3 | 42/42 | 42/42 | 42/42 | 0.78 ms | 0.76 ms | 0.75 ms |
| 6000.0.70f1 | 42/42 | 42/42 | 42/42 | 1.27 ms | 1.31 ms | 1.27 ms |
| 6000.3.24f1 | 42/42 | 42/42 | 42/42 | 1.24 ms | 1.23 ms | 1.23 ms |
| 6000.7.1f1 | 45/45 | 45/45 | 45/45 | 1.10 ms | 1.13 ms | 1.09 ms |

三轮各 171 项通过。后三列是独立源码版本每 10,000 次按键匹配的耗时，取 7 轮中位数。三类输入在预热后均为 0 次 GC.Alloc。此处只计匹配函数。节点定位、反射调用、Unity 展开子树和窗口重绘另有开销。Project 行、Hierarchy 组件与溢出按钮、Inspector 文件夹标题也通过了预热后无托管分配的回归检查。

### 快捷键行为

- 分别把 Hierarchy 和 Project 的主键录为 K 和 J，直接检查 `ProjectSettings/EditorPlus` 中的键值，关闭 Unity 后以新进程验证 K、Alt+K、J 和 Alt+J。操作范围限于悬停或选择的节点。覆盖传统 Hierarchy、Project 单列和双列，6.7 另测新版 Hierarchy。
- 在原生窗口中发送键盘事件，验证旧键失效、单层切换保留子级状态、递归切换不影响兄弟节点、禁用后不再响应。悬停测试使用鼠标移动事件、实际行坐标与插件的命令分发入口。未用物理键鼠验证不同应用之间的焦点切换。
- 旧版设置可读取 `_toggle._key`。覆盖设置对象被替换后读取新键、取消、清空、恢复默认和撤销。旧版在测试条件下也能录制常见字母键，未把原始现象归因于特定物理键。
- 四版传统窗口隐藏物体图标前后的场景标题截图逐像素一致。新版窗口另外验证行回收、文字占位和场景图标。原生 Audio 设置页切换前后截图一致。
- 当前安装包含 166 个文件。实装内容已逐项核对，6.0 和 6.3 缓存清单额外包含 Unity 写入的 `_fingerprint`。源码、安装包及共存三轮均在专用工程中逐个运行。
- 早期并行基线运行时发生图形设备重置，后续改为逐个运行。6.0 安装包首轮在测试结果写出后发生一次 `TcpMessagingSession::OnTcpStreamDestroyed` 原生退出崩溃，同包单独复跑 42 项通过并正常退出。6.7 共存日志包含 MGF 自身的静态字段分析警告。
- [Unity 6.5](https://docs.unity.com/en-us/engine/6000.5/script-reference/unity/hierarchy/hierarchyviewmodel/getnodeswithflags) 与 [6.6](https://docs.unity.com/en-us/engine/6000.6/script-reference/unity/hierarchy/hierarchyviewmodel/getnodeswithflags) 对照了新版树的节点查询 API。6.1、6.2、6.4 仅核对代码分支。经典树布局与快捷键入口依赖编辑器内部接口，升级时应复测。
- 本机原始记录在 `Library/EditorPlus/TreeKeys/` 中。主要目录有 `final`、`mgf`、`package`、`package-retry`、`save`、`restart-final`。下方保留较早版本的性能对照和验收数据。

## 首轮发布审查记录

| Test 工程 | Unity 编辑器 | 独立源码 | 本地安装包 | 与 MGF 共存 |
| --- | --- | ---: | ---: | ---: |
| Test-2022.3 | 2022.3.62f3 | 36/36 | 36/36 | 36/36 |
| Test-6.0 | 6000.0.70f1 | 36/36 | 36/36 | 36/36 |
| Test-6.3 | 6000.3.24f1 | 36/36 | 36/36 | 36/36 |
| Test-6.7 | 6000.7.1f1 | 37/37 | 37/37 | 37/37 |

三轮各 145 项通过，均无跳过。独立源码和本地安装包测试临时移除了 MGF 依赖。共存测试使用本地 MGF 源码快照，避开跨版本导入导致的原仓库元数据变化。测试后四个工程的清单与锁文件已逐字节恢复。

- 四版都从 `.tgz` 加载了 153 个文件。6.0 和 6.3 在缓存的 `package.json` 中添加了 `_fingerprint`，除此之外内容与压缩包一致。
- 从候选 Git 索引导出不含 Library 的完整演示工程，6.7 首次导入通过 37/37。插件源码和四份项目配置保持一致。没有向远端推送或从远端安装。
- 单独使用关闭模块、图标上限 1、自定义名称的配置运行当时的套件，通过 141/141。四个工程共 16 份配置在测试前后逐字节一致。
- 6.1、6.2、6.4、6.5、6.6 只核对了行事件、对象编号及新版 Hierarchy 绑定分支。未覆盖这些版本的实机运行、深色主题截图、其他操作系统或 Player 构建。
- 2022.3 源码测试的日志包含 Android 设备扫描进程退出提示。6.7 共存时 MGF 有静态字段分析警告。首次导入演示工程有 URP 着色器平台提示。上述运行均未发现 Editor Plus 编译错误或警告。

## 性能

对同一个 30 条默认规则的 Folder Styles 页面，测量 480 × 810 逻辑像素窗口中一次 Repaint 的耗时及当前线程的 GC.Alloc 样本数。每列取 9 次采样的中位数。GC 数值是分配事件次数，不代表字节数。

| Unity | 重绘耗时，毫秒 | 每次重绘 GC.Alloc | 5,000 条逆序名称规则建索引，毫秒 |
| --- | ---: | ---: | ---: |
| 2022.3 | 4.75 → 2.76 | 487 → 125 | 15.71 → 8.05 |
| 6.0 | 6.60 → 3.97 | 659 → 295 | 15.85 → 7.99 |
| 6.3 | 7.37 → 4.66 | 659 → 295 | 16.07 → 8.28 |
| 6.7 | 6.35 → 3.71 | 658 → 294 | 15.44 → 8.09 |

索引测试在失效后执行第一次名称命中，计时包含直接和继承索引的建立。输入按名称降序排列，专门检查有序插入需要反复移动元素的情况，取 7 次中位数。默认 30 条同类样本的构建耗时约为 0.013 毫秒。

以下为优化后独立源码测试的耗时中位数，单位为毫秒。名称未命中按 1,000 次计，绘制入口按 100 次计。

| Unity | 30 条规则 | 530 条规则 | Project 行 | Hierarchy 组件 | 窄列溢出 | Inspector 标题 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 2022.3 | 0.39 | 0.63 | 1.55 | 1.19 | 1.33 | 0.55 |
| 6.0 | 0.39 | 0.63 | 1.62 | 1.36 | 2.03 | 0.56 |
| 6.3 | 0.43 | 0.69 | 2.12 | 1.94 | 2.49 | 0.63 |
| 6.7 | 0.43 | 0.65 | 1.95 | 1.87 | 2.51 | 0.67 |

名称查找预热 20 次，绘制预热 16 次，计时 7 轮。表中入口、名称命中与名称继承在三轮安装测试中均通过预热后 0 次 GC.Alloc 的断言。首次图标加载、GUID 继承、菜单弹出、设置页面和整个窗口不在该断言范围内。四个版本并行运行，计时受机器负载影响。

## 行为与视觉检查

- 传统 Hierarchy 实际点击第二个同类型组件、切换物体并撤销。6.7 另测新版窗口的行复用、筛选、增添组件、切换显示选项、限制图标与重复注册。
- 设置页首次打开不写配置，首页开关的撤销重做只更新对应模块。窄窗口下标题、组件图标、Icon Limit 逐级缩进 15 个逻辑像素。四版原生 Audio 设置页切换前后截图一致。
- Folder Styles 单页连续滚动，实际输入规则名、验证落盘与撤销，滚到末尾新增第 31 条，恢复默认后撤销。匹配测试覆盖同名、大小写、非 ASCII、前缀、GUID 移动和继承。
- 验证 Project 展开父目录时的真实窗口状态，复核展开图标、列表和网格截图。验证仅树线的缓存条目可以为 Inspector 补全样式。单独核对颜色和角标，检查最后一个订阅者退出后缓存释放。
- [架构与维护](ImplementationPlan.zh-CN.md) 说明版本适配、行缓存和配置的职责划分。

## 复测与打包

使用专用测试工程，安装对应版本的 Unity Test Framework。在 `Packages/manifest.json` 中配置包依赖，并把 `com.zheliku.unity-editor-plus` 加入 `testables`。测试会临时打开窗口、创建物体并使用撤销栈。在 EditMode 运行 `UnityEditorPlus.Editor.Tests`，也可向对应版本的 Unity.exe 传入以下参数。

```text
-batchmode -projectPath <project> -runTests -testPlatform EditMode -assemblyNames UnityEditorPlus.Editor.Tests -testResults <results.xml> -logFile <unity.log>
```

将环境变量 `EDITORPLUS_CAPTURE` 指向已有目录可保存窗口截图。本次原始证据在本机 `Library/EditorPlus/ReleaseAudit/`。其中 `before` 和 `index-before` 为两组基线，`final`、`tar`、`mgf`、`custom`、`fresh` 为各轮结果。

在仓库根目录使用 Python 3.10 或更新版本，仅需标准库。

```text
python -B -m unittest discover -s Tools
python Tools/release.py --unitypackage --tag v0.1.1
```

[发布检查工具](../Tools/release.py) 核对元数据、程序集隔离、依赖、文件类型、GUID 和文档链接。安装包位于 `Builds/`。完成暂存后，使用 `python Tools/release.py --staged --unitypackage` 比对 Git 中的包内容和图片，并检查暂存差异。插件图标、说明截图和演示模板的小图标都直接存储在 Git 中。

## 迁移旧配置

关闭目标工程的 Unity 编辑器，然后运行 `python Tools/migrate_workspace.py "项目目录"`。[迁移工具](../Tools/migrate_workspace.py) 读取旧版文本文件 `ProjectSettings/ModernGameFramework.Editor.asset`，按模块生成五份配置。它保留源文件、跳过已有目标文件。旧版 Project 开关同时作为新 Inspector 开关的初值。若仍安装带 Workspace 的旧版 MGF，迁移后关闭旧增强，避免重复绘制。

四版旧配置副本均已验证规则保留及重复运行结果一致。工具测试还覆盖空规则、缺失字段、不覆盖已有文件、资源元数据错误和重复打包。
