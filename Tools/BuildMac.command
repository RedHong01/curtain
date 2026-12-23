#!/bin/bash
set -uo pipefail

CURTAIN_SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)" || exit 1
CURTAIN_PROJECT_ROOT="$(cd "$CURTAIN_SCRIPT_DIR/.." && pwd)" || exit 1

python3 - "$CURTAIN_PROJECT_ROOT" <<'PY'
import datetime
import pathlib
import plistlib
import re
import subprocess
import sys
import time

project = pathlib.Path(sys.argv[1])
version_text = (project / "ProjectSettings/ProjectVersion.txt").read_text()
version = re.search(r"^m_EditorVersion: (.+)$", version_text, re.MULTILINE).group(1)
editor = pathlib.Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents/MacOS/Unity"
if not editor.is_file():
    sys.exit(f"没有找到 Unity {version}：{editor}")

stamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
output = project / "Builds" / f"Curtain_Mac_{stamp}"
output.mkdir(parents=True, exist_ok=False)
app = output / "Curtain_Mac.app"
build_log = output / "UnityBuild.log"
smoke_log = output / "MacSmokeTest.log"

def run():
    print(f"正在构建 Mac 版，日志：{build_log}", flush=True)
    try:
        result = subprocess.run([
            str(editor), "-batchmode", "-nographics", "-quit",
            "-projectPath", str(project), "-buildTarget", "StandaloneOSX",
            "-buildOSXUniversalPlayer", str(app), "-logFile", str(build_log),
        ], cwd=project, timeout=3600)
    except subprocess.TimeoutExpired as error:
        tail = "\n".join(build_log.read_text(errors="replace").splitlines()[-20:]) if build_log.is_file() else "没有生成构建日志。"
        raise RuntimeError(f"Unity 构建超过 60 分钟，已停止本次构建进程。最后日志：\n{tail}") from error
    if result.returncode:
        raise RuntimeError(f"Unity 构建失败（退出码 {result.returncode}），请查看 {build_log}")

    with (app / "Contents/Info.plist").open("rb") as stream:
        info = plistlib.load(stream)
    binary = app / "Contents/MacOS" / info["CFBundleExecutable"]
    architectures = subprocess.check_output(["/usr/bin/lipo", "-archs", str(binary)], text=True).split()
    if not {"arm64", "x86_64"}.issubset(architectures):
        raise RuntimeError(f"构建不是 Mac 通用版本（当前架构：{architectures}）。请在 Unity Mac Build Profile 中选择 Intel + Apple silicon 后重新运行。")

    data = app / "Contents/Resources/Data"
    for name in ("globalgamemanagers", "globalgamemanagers.assets", "level0", "resources.assets", "sharedassets0.assets"):
        path = data / name
        if not path.is_file() or path.stat().st_size < 1024:
            raise RuntimeError(f"构建数据缺失或不完整：{path}")

    print("正在进行 20 秒启动测试……", flush=True)
    with (output / "MacSmokeConsole.log").open("w") as console:
        player = subprocess.Popen([
            str(binary), "-batchmode", "-nographics", "-logFile", str(smoke_log),
        ], cwd=output, stdout=console, stderr=subprocess.STDOUT)
        try:
            deadline = time.monotonic() + 20
            while time.monotonic() < deadline:
                if player.poll() is not None:
                    raise RuntimeError(f"启动测试提前退出（退出码 {player.returncode}），请查看 {smoke_log}")
                time.sleep(0.5)
            log = smoke_log.read_text(errors="replace") if smoke_log.is_file() else ""
            if "UnloadTime:" not in log:
                raise RuntimeError(f"启动测试未确认场景加载完成，请查看 {smoke_log}")
            failures = re.findall(
                r"^.*(?:is corrupted|Position out of bounds|serialization layout mismatch|\b(?:\w+Exception)\b|Fatal error|Crash!!!).*$",
                log, re.IGNORECASE | re.MULTILINE,
            )
            if failures:
                raise RuntimeError("启动测试检测到错误：\n" + "\n".join(failures[:8]))
        finally:
            if player.poll() is None:
                player.terminate()
                try:
                    player.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    player.kill()
                    player.wait()

    archive = output / "Curtain_Mac.zip"
    subprocess.run([
        "/usr/bin/ditto", "-c", "-k", "--sequesterRsrc", "--keepParent", str(app), str(archive),
    ], check=True)
    print(f"Mac 通用版本构建完成，启动测试通过。\n应用：{app}\n压缩包：{archive}", flush=True)
    subprocess.run(["/usr/bin/open", "-R", str(archive)], check=False)

try:
    run()
except (OSError, RuntimeError, subprocess.SubprocessError) as error:
    print(f"\n未完成：{error}\n本次日志保存在：{output}", file=sys.stderr)
    sys.exit(1)
PY

CURTAIN_RESULT=$?
if [[ -t 0 ]]; then
    read -r -p "按回车关闭窗口……"
fi
exit "$CURTAIN_RESULT"
