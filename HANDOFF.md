# Duo Curtain 总交接

更新于 2026-12-22。仓库是公开的，不要在这里写私人信息。

- 字体的细节见 `HANDOFF-字体.md`，检查脚本在 `Tools/FontCheck`
- WebGL 重建和网站发布的细节见 `HANDOFF-WebGL.md`（由 WebGL 对话来写；如果找不到，说明那边没来得及写）

## 先看这里

1. **PR 还开着，先别合并**：https://github.com/RedHong01/curtain/pull/2 ，从 `chore/untrack-generated-files` 合并到 `master`，8 个提交，没有冲突，仓库没有 CI。
2. **合并前差一处修复**：WebGL 模板位置写错，从仓库构建 WebGL 会失败。要把 `APPLICATION:DuoCurtain` 改成 `PROJECT:DuoCurtain`，共两处：
   - `Assets/Scripts/Editor/DuoCurtainWebGLBuildOptimizer.cs` 第 27 行
   - `ProjectSettings/ProjectSettings.asset` 第 806 行

   `master` 上本来就有这个错。WebGL 对话已在副本里用这个修复构建成功，见 `HANDOFF-WebGL.md`。建议同时在 `.gitignore` 里加上 `/WebGL.Archive/`：在项目里构建 WebGL 会生成它，里面是带旧字体的旧包，目前没有被忽略。提交和推送前要先得到 Red 同意。
3. **本地先别切回 `master`**：本地 `master` 还在追踪 `Builds/Curtain_Mac`、`Builds/Curtain_Web` 和 `WebGL` 里的旧构建。切过去会覆盖硬盘上的同名文件，再拉取合并后的版本就会删掉它们。合并后，留在当前分支上运行下面这条，再切换就不会碰到它们：

   ```bash
   git fetch origin master:master
   ```

## Red 要什么（原话）

- “帮我看一下是否所有被追踪的内容都是必要的”：当时 GitHub Desktop 里有 11,300 个待提交的改动。
- “开始清理”：同意修正 `.gitignore`，删除 46 个没用的文件和 4 个空文件夹。
- “Commit the working tree changes with a sensible message.”
- “等字体任务完成”：这是对“要不要推送并开合并到 master 的 PR”的回答。字体任务完成后，已推送并开了 PR。

## 做完了什么

都在 `chore/untrack-generated-files` 上，已推送：

| 提交 | 内容 |
|---|---|
| `6478370` | 更新 `.gitignore`；删除 26 个 `ShaderGraphSettings N.asset`、16 个 `PerformanceTestRun… N` 文件、4 个指向空文件夹的 `… 3.meta` |
| `073a315` | 修复 `DuoCurtainWebGLBuilder.cs` 的语法错误；改 `DuoCurtainWebGLBuildOptimizer.cs`；补全 7 个 `.meta`；新增 `Tools/BuildMac.command` |
| `fb01f67` | Hiragino Sans GB 换成 Noto Sans CJK SC（OFL），重建 `Cjk UI SDF.asset`，改两个字体脚本 |

另外 5 个提交（`3819aa2` 到 `176bcf6`）是更早做的，这次一起推送。它们让 1,187 个旧构建和日志不再被追踪。

已检查：Mac 构建成功，20 秒启动测试通过；游戏脚本、预制体和 RedScene 里用到的 341 个中文字和标点，新字体都有。

## 没做完、没检查的

- PR 没合并。WebGL 修复放进去后，PR 说明里“没有测试 WebGL”那句也要更新。
- Windows 版没有构建过。
- 清理后，没有在 Unity 编辑器窗口里打开项目看过。
- 仓库还在开着 iCloud 同步的桌面上，会不断冒出带编号的副本，`.git` 里已有 17 个 `index N`。应该搬到 iCloud 之外，做法见 `DEVELOPMENT_ENVIRONMENT.md`。搬之前先关掉 Unity 和 GitHub Desktop，并确认没有对话在用这个文件夹。
- 旧字体和旧构建还在 Git 历史里，彻底清除需要改写历史。
- 还没提交的新文件：三份交接文件、`Tools/FontCheck`、`Tools/WebGLRelease`、`.claude/launch.json`（最后这个不是这个对话建的）。

## 怎么运行和检查

- Unity 版本：6000.3.10f1（见 `ProjectSettings/ProjectVersion.txt`）。主场景是 `Assets/Scenes/RedScene.unity`。
- Mac 构建加启动测试：先关掉 Unity 里的这个项目，再双击 `Tools/BuildMac.command`。结果在 `Builds/Curtain_Mac_<时间>/`，最近一次是 `Builds/Curtain_Mac_20261222_182901/`。
- 提交前看 `git status`：不应该出现 `Library 2`、`Builds`、`WebGL`、`output`、`generated_images`，也不该有带编号的副本。
- 推送前检查新增内容里有没有大文件、密钥和私人信息，因为仓库是公开的。

## Red 定过的规矩

- 开发规则见 `AGENTS.md`；哪些内容该进 Git 见 `DEVELOPMENT_ENVIRONMENT.md`。
- Unity 缓存、自动生成的文件和 AI 输出不进 Git。
- 给建议前先查 Whyspace，并在那里记录决定、产出和任务。没有连接时要直说，并列出需要手动记录的内容。

## 还等 Red 决定

1. WebGL 模板修复要不要放进这个 PR，以及何时合并。建议先放进去再合并。
   - 另外，WebGL 新包已验证但没有发布，线上仍是带旧字体的包。要不要发布也等 Red 决定，做法见 `HANDOFF-WebGL.md`。
2. 合并前要不要备份 `Builds/Curtain_Mac`、`Builds/Curtain_Web` 和 `WebGL`，约 414 MB。
3. 能不能接受新字形：英文和数字（包括标题 CURTAIN）比原来略窄、略粗。
4. 何时把仓库搬出 iCloud。
5. 不急：
   - `Library 2`（1.1 GB）只是被忽略，还在硬盘上，可以删。
   - `output` 和 `generated_images` 是另一个项目的图，也还在硬盘上，可以移走。
   - `Assets/ae2unityshader` 的 AE 导出（159 MB），RedScene 没有用到。
   - `Tools/LanSyncDashboard` 和 `Tools/iPadOnlyDisplay` 与游戏无关。

## Whyspace 待手动记录

这个对话没有连接 Whyspace，没查过也没记录过。

- 决定：生成的文件不进 Git；中文字体改用 Noto Sans CJK SC（OFL）。
- 已完成的任务：清理追踪内容、替换字体。
- 待办：修 WebGL 模板设置、合并 PR、把仓库搬出 iCloud。
