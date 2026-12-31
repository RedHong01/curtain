# 交接：WebGL 重建和网站发布

写于 2026-12-22 晚。仓库是公开的，不要在这里写私人信息。总交接见 `HANDOFF.md`，字体见 `HANDOFF-字体.md`。

## 停在哪，下一步

新的 WebGL 包已经构建并验证，**还没有发布**。线上仍是带 Hiragino Sans GB 的旧包。没有正在跑的任务。

下一步：等 Red 决定要不要发布。同意就按下面“怎么发布”做；暂不发布的话，包留在 `Builds/Curtain_Web_20261222/` 就算完成。

## Red 要什么

Red 在这个对话里的原话只有一句，回答“从哪份代码构建”：

> 用当前工作区

任务由「把 macOS 商业字体换成开源中文字体」转达，原文要点：

> 用换好字体的代码重新构建 Duo Curtain 的 WebGL 包，在浏览器里验证，经用户同意后更新网站，让公开页面不再分发 Hiragino Sans GB。

> 报告新旧包的大小。覆盖网站目录、提交、推送之前，都先征得用户同意。

> 完成标准：新的 `.data` 里搜不到 `Hiragino`；浏览器里中文显示正常；用户同意后网站已更新，线上页面能打开。如果用户决定暂不发布，就停在本地构建并说明位置。

## 做完了什么

- 从当时的工作区快照构建，已核对和提交 `fb01f67` 一致，另加下面说的模板修复。在临时副本里构建，没有动项目文件夹。
- 新包在 `Builds/Curtain_Web_20261222/`（Git 忽略）。截图和两次构建的日志在 `Builds/Curtain_Web_20261222_notes/`：第一次因模板写错失败（19:10），第二次成功（20:50，约 91 分钟，当时机器很忙）。

| | 线上旧包 | 新包 |
|---|---|---|
| `.data` | 42,803,813 | 19,640,542 |
| `.wasm` | 47,751,515 | 35,492,189 |
| 总大小 | 91.0 MB | 55.5 MB |

- 字体：新包解压后搜 Hiragino、PingFang、YaHei、STHeiti 都是 0 处，中文字体是 NotoSansCJKsc-Regular（OFL）。网站上另外两个游戏包 `dad` 和 `innovative-game-mechanic-redw` 也查过，没有 Hiragino。
- 浏览器（Chromium）：标题、设置、暂停、商店（含购买确认）和中英切换，中文都正常，控制台没有错误。线上旧包会报 `sharedassets0.assets` 和 `level0`“文件损坏”。
- 网站：在网站的临时副本里演练过替换。网站自带的 `scripts/audit-playable.mjs`（只跑 Curtain）两部分都通过；抽屉那部分第一次因机器太忙超时，把等待放宽到 150 秒后通过。

## 改过哪些文件

项目里只新增了这些，都还没提交：

- `HANDOFF-WebGL.md`
- `Tools/WebGLRelease/check_webgl_fonts.py`：解压 `.data`，列出里面的字体，并搜索指定文字
- `Tools/WebGLRelease/install_package.py`：把新包放进网站的 `curtain-play` 目录，默认只预演

网站仓库没有任何改动。

## 怎么发布（先得到 Red 同意）

网站仓库是 `RedHong01/ReDInAStrike.com`，GitHub Pages 发布 `main` 分支的 `docs/`。本机位置见个人 CLAUDE.md 的仓库对照表，下面写作 `$SITE`。在本项目根目录运行：

1. 预演，不改文件：

   ```bash
   for d in public docs; do python3 Tools/WebGLRelease/install_package.py Builds/Curtain_Web_20261222 Assets/Fusion/Resources/Fonts "$SITE/$d/curtain-play"; done
   ```

   应该是：每个目录删 4 个 `Curtain_Web.*`，放入新包和两份字体许可文本，编号重复文件都在 untouched 里。
2. 同一条命令，在 `curtain-play"` 后面加 ` --apply`，真正替换。
3. 只提交这两个路径。网站工作区里有「迷你版本滑动行为」对话的 16 个未提交文件，不要带上，也不要覆盖。也不要跑网站的 `build` 来重新生成 `docs/`，那会把那些改动一起发布；一定要跑的话先告诉 Red：

   ```bash
   git -C "$SITE" add -A -- public/curtain-play docs/curtain-play
   ```

   ```bash
   git -C "$SITE" commit -m "Replace Curtain WebGL build: Noto Sans CJK SC instead of Hiragino Sans GB" -- public/curtain-play docs/curtain-play
   ```

4. 推送前用 `git -C "$SITE" log origin/main..main` 确认只多了这一个提交，再推送 `main`。
5. 检查线上：打开 `https://redhong01.github.io/ReDInAStrike.com/curtain/` 玩一下；旧地址 `curtain-play/Build/Curtain_Web.data` 应该是 404；下载线上的新 `.data`，用 `check_webgl_fonts.py` 再查一次。

不要用 `DuoCurtainWebGLPublishPipeline`：它会清空整个 `docs/curtain-play`（连 Git 里没有的编号重复文件一起删），然后直接提交推送，而且默认目录名 `curtain` 也不对。

## 怎么重新构建

- 先修模板，否则一定失败：`Assets/Scripts/Editor/DuoCurtainWebGLBuildOptimizer.cs` 第 27 行和 `ProjectSettings/ProjectSettings.asset` 第 806 行，把 `APPLICATION:DuoCurtain` 改成 `PROJECT:DuoCurtain`。`APPLICATION:` 指 Unity 自带模板，而这个模板在项目的 `Assets/WebGLTemplates` 里。改后构建成功，说明修复有效。
- 建议在项目副本里构建，只需要 `Assets`、`Packages`、`ProjectSettings`、`Library` 四个文件夹。直接在项目里构建有两个副作用：
  - 会改 `ProjectSettings.asset` 和 `GraphicsSettings.asset`。
  - 会把旧的 `WebGL/` 移到 `WebGL.Archive/`。这个文件夹 Git **没有忽略**，里面是带 Hiragino 的旧包，不要提交。
- 命令（`$COPY` 是副本位置，Unity 版本 6000.3.10f1）。结果在副本的 `WebGL/`：

  ```bash
  /Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$COPY" -buildTarget WebGL -executeMethod DuoCurtain.Editor.DuoCurtainWebGLBuilder.BuildReleasePackageBatch -logFile webgl-build.log
  ```

- 检查字体。`.data` 里面是压缩的，直接 `grep` 会漏：

  ```bash
  python3 Tools/WebGLRelease/check_webgl_fonts.py Builds/Curtain_Web_20261222/Build/*.data Hiragino
  ```

- 看画面：用任意静态服务器打开包目录。默认就是中文。点击前先移动鼠标。任意键开始，空格暂停，回车开商店。

## 没做完、没检查的

- 没有发布，所以线上页面还没换。
- 模板修复没有放进仓库。
- 没在 Safari、Firefox 或手机上测过。
- 没在浏览器里看死亡画面和户外警告（Mac 版看过，见 `HANDOFF-字体.md`）。
- 旧包和旧字体仍在两个仓库的 Git 历史里。
- 原来就有、没有处理的小问题，新旧包都一样：
  - 窗口比例和 16:10 不同时，画布会比窗口高，页面出现滚动条。
  - 控制台反复提示 `Trying to get length of sound which is not loaded yet`。
  - `FusionIntegrity` 在网页里写不了日志，会有一条警告。

## 发布后网站上会变的

- 游戏会带上 7 月 2 日之后的改动（墙体边界、门、敌人、理智值等）。
- 标题 CURTAIN 的字形略窄、略粗。
- 单独打开游戏页时，浏览器标签从 `Curtain` 变成 `curtain`（来自项目的 Product Name）。

## 规矩

- 覆盖网站目录、提交、推送之前，都先得到 Red 同意。
- 网站 `docs/curtain-play` 里的编号重复文件（`Curtain_Web 2.data` 等）不要误提交，要删先问 Red。
- 不要把 macOS 或 Windows 的系统字体放进项目。
- 其他规则见 `AGENTS.md`。
- Whyspace 没有连接，还没记录。要手动记：用 `fb01f67` 的内容构建 WebGL；新包在 `Builds/Curtain_Web_20261222`，待发布。

## 等 Red 决定

1. 要不要现在把新包发布到网站。
2. 要不要把模板修复放进 [PR #2](https://github.com/RedHong01/curtain/pull/2)。建议在合并之前放。
3. 要不要改写 Git 历史，彻底清除旧包和旧字体。
