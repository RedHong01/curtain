# 交接：中文字体替换

写于 2026-12-22 21:00。项目总交接由「追踪内容必要性审查」写，WebGL 重建由「重建并发布 WebGL」写，这里不重复。

## 停在哪，下一步

字体替换已完成并提交为 `fb01f67`，在 [PR #2](https://github.com/RedHong01/curtain/pull/2) 里，**还没合并**。合并之前，公开的 `master` 上仍是旧字体。没有正在跑的任务，也没有未提交的字体改动。

下一步：等 Red 决定是否合并。合并后，字体这件事只剩下面“等 Red 决定”里的几项。

## Red 要什么

这个会话没有直接收到 Red 的原话。任务由「追踪内容必要性审查」转达，转达的原文：

> 用开源许可的简体中文字体（优先 Noto Sans SC 或思源黑体，SIL OFL 1.1）替换 `Assets/Fusion/Resources/Fonts/Hiragino Sans GB.ttc`，并保证游戏里的中文界面照常显示。

> 尽量选体积更小的单字重或子集字体，减小构建体积，并报告前后大小。

> 下载字体前先告诉用户文件名、来源和大小，得到同意再下载；把 OFL 许可文本和字体放在一起。

> 只改与字体有关的文件，不要提交、不要切换分支。

提交、推送和开 PR 是「追踪内容必要性审查」做的，它说这是 Red 之前交代的。

## 换了什么

| 文件 | 改动 |
|---|---|
| `Assets/Fusion/Resources/Fonts/Hiragino Sans GB.ttc` | 删除（23.5 MB） |
| `Assets/Fusion/Resources/Fonts/NotoSansCJKsc-Regular-Subset.otf` | 新增（1.6 MB）：ASCII、Latin-1、GB2312 全集，共 7617 个字符 |
| `Assets/Fusion/Resources/Fonts/NotoSansCJKsc-OFL.txt` | 新增：许可文本 |
| `Assets/Fusion/Resources/Fonts/Cjk UI SDF.asset` | 重建，GUID 不变（`489174d0a922443c8ac1fa7014db7b64`） |
| `Assets/Scripts/RuntimeTileMesh/Editor/CjkUiFontAssetBuilder.cs` | 指向新字体；字体缺失时只报错，不再复制系统字体；固定行高，保持原来的版式 |
| `Assets/Scripts/Editor/CrossPlatformEditorUtility.cs` | 删掉系统中文字体的候选列表和查找函数 |

结果：Mac 构建总大小从 139.2 MB 降到 119.3 MB。最新构建在 `Builds/Curtain_Mac_20261222_182901/`（不进 Git），20 秒启动测试通过。

旧的 `Cjk UI SDF.asset` 从 2026-07-05 的提交 `8744eeb6` 起就是损坏的，按当时的仓库构建，中文全是 □。重建后，RedScene 的 67 处中文文本没有一处缺字。

## 授权结论

- Hiragino Sans GB 是 macOS 自带的商业字体，一般不允许随公开仓库或游戏再分发，所以移除。
- Noto Sans CJK SC 1.004 采用 SIL OFL 1.1，可以修改、做子集、随游戏和仓库分发。条件是附上版权和许可文本，并且不单独出售字体。许可文本已放在字体旁边，字体文件里也保留了许可信息。
- 源文件与 `github.com/notofonts/noto-cjk` 标签 `v1.004` 的 `NotoSansCJKsc-Regular.otf` 哈希一致（git blob `741201b053b3af12909569d24998691a7b961874`）。
- 仓库当前版本只剩三个字体文件：Bayon、LiberationSans 和这个子集，都是 OFL 1.1。

## 没做完、没检查的

- 旧字体仍在 Git 历史里。早期提交里的构建包也可能带着它，没有逐个查。
- 没有构建 Windows 版。WebGL 见它自己的交接。
- 中文画面只在 Mac 播放器里检查过，共七个：标题、设置、户外警告、暂停、商店、买不起、死亡。没有在编辑器的 Play 模式里看过，也没有逐个检查英文界面。
- Unity 只在项目副本里跑过，换字体后还没有人用 Unity 打开过这个项目文件夹。第一次打开会重新导入字体，属于正常情况。
- 在编辑器里玩过之后，`Cjk UI SDF.asset` 可能显示有改动：动态图集会自动加入新字。这类改动不需要提交。
- GB2312 以外的字（繁体、生僻字）会显示成 □，需要重做子集。
- 另外发现、没有处理：游戏每次启动都会往 `.app` 里写 `FusionIntegrityPlayLog.txt`，会让应用签名失效。

## 怎么检查

脚本在 `Tools/FontCheck/`，用法见里面的 `README.md`。

1. 有没有混入别的字体：运行 `find_fonts.py`，会按文件内容列出仓库里的所有字体和许可。
2. 重建字体资源：Unity 菜单 Tools → Duo Curtain → Fusion → Rebuild CJK UI TMP Font Asset。之后 `.meta` 里的 GUID 应该不变。
3. 看画面：打开 Mac 构建，语言设为中文，依次看上面七个画面里有没有 □。
4. 自动截图检查：用 `FontProbe.cs`，步骤见 `README.md`。

## 等 Red 决定

1. 是否合并 PR #2。
2. 要不要改写 Git 历史，彻底清除旧字体。
3. 标题 CURTAIN 的字形也跟着变了，比原来窄、略粗。接受现状，还是给标题单独指定字体。
4. 测试包曾覆盖这台电脑上保存的游戏设置（音量、分辨率、窗口模式，语言也可能变成中文）。旧值找不回来，前三项已回到默认值；如果以前调过，需要 Red 自己重设。
5. Whyspace 没有连接，什么都没记录。需要手动记：决定“中文字体从 Hiragino Sans GB 换成 Noto Sans CJK SC（OFL）”；任务“合并 PR #2，更新网站的 WebGL 包”。
