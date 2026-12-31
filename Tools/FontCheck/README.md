# 中文字体检查工具

背景见项目根目录的 `HANDOFF-字体.md`。以下命令都在项目根目录运行。

## 查仓库里有哪些字体

按文件内容识别，不看扩展名，并列出名称和许可：

```bash
uv run --no-project --with fonttools python Tools/FontCheck/find_fonts.py .
```

## 重做字体子集

需要 HarfBuzz 的 `hb-subset`，以及官方的 `NotoSansCJKsc-Regular.otf`（`github.com/notofonts/noto-cjk`，标签 `v1.004`）。要增加 GB2312 以外的字，先改 `make_unicodes.py`。

```bash
Tools/FontCheck/make_subset.sh <NotoSansCJKsc-Regular.otf> Assets/Fusion/Resources/Fonts/NotoSansCJKsc-Regular-Subset.otf
```

用同一个源文件重跑，结果与仓库里的字体逐字节相同。之后在 Unity 里运行 Tools → Duo Curtain → Fusion → Rebuild CJK UI TMP Font Asset。`check_subset.py` 可以核对覆盖范围和许可信息，用法写在文件开头。

## 自动截图，检查缺字

探针会依次打开七个中文画面并截图，逐个文本记录缺字和位置。它不能放进项目本身：

1. 复制一份项目（`Assets`、`Packages`、`ProjectSettings`、`Library`）。
2. 在副本里把 `FontProbe.cs` 放进 `Assets/FontProbe/`，把 `FontProbeBuild.cs` 放进 `Assets/FontProbe/Editor/`。
3. 用项目的 Unity 版本构建：`Unity -batchmode -quit -projectPath <副本> -buildTarget StandaloneOSX -executeMethod FontProbeBuild.Build -out <Probe.app>`。
4. 运行 `Tools/FontCheck/run_probe.sh <Probe.app> <输出文件夹>`，得到截图和 `texts.tsv`。
5. 运行 `python3 Tools/FontCheck/compare_probe.py new-font <输出文件夹>`，看 `missing-chars` 是否为 0。

`run_probe.sh` 发现探针和游戏共用 bundle ID 时会拒绝运行，因为那样会覆盖本机保存的游戏设置。

`FontProbeBuild.cs` 从用过的版本精简而来，只检查过能编译，还没有用它完整构建过。
