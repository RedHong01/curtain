// Test-only. Copy it into Assets of a throwaway copy of the project, never into the project itself.
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DuoCurtain.RuntimeTileMesh;
using TMPro;
using UnityEngine;

public sealed class FontProbe : MonoBehaviour
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static string outDir;
    private static readonly StringBuilder Log = new StringBuilder();
    private readonly StringBuilder rows = new StringBuilder(
        "step\tobject\ttext\tfont\trendered\tmissing\tatlasPages\tfontSize\trectW\trectH\tprefW\tprefH\toverflow\tglyphMinY\tglyphMaxY\tcenterOffsetY\n");
    private bool forceOutside;
    private PlayerControl player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-fontProbe");
        if (i < 0 || i + 1 >= args.Length) return;
        outDir = args[i + 1];
        Directory.CreateDirectory(outDir);
        Application.runInBackground = true;
        // Stay in a muted window (this build has its own product name, so the real game's preferences are untouched).
        PlayerPrefs.SetInt("DuoCurtain.Settings.FullscreenMode", (int)FullScreenMode.Windowed);
        PlayerPrefs.SetInt("DuoCurtain.Settings.ResolutionWidth", 1600);
        PlayerPrefs.SetInt("DuoCurtain.Settings.ResolutionHeight", 900);
        PlayerPrefs.SetFloat("DuoCurtain.Settings.MasterVolume", 0f);
        Application.logMessageReceived += (m, s, t) =>
        {
            if (t != LogType.Log || m.Contains("Cjk") || m.Contains("font")) Log.AppendLine("[" + t + "] " + m);
        };

        int f = Array.IndexOf(args, "-fontProbeFont");
        if (f >= 0 && f + 1 < args.Length)
        {
            TMP_FontAsset reference = Resources.Load<TMP_FontAsset>(args[f + 1]);
            typeof(CjkUiFontUtility).GetField("cachedFont", Any).SetValue(null, reference);
            Log.AppendLine("[probe] override font = " + (reference != null ? reference.name : "NULL"));
        }

        GameObject go = new GameObject("FontProbe");
        DontDestroyOnLoad(go);
        go.AddComponent<FontProbe>();
    }

    private IEnumerator Start()
    {
        DuoCurtainLocalization.CurrentLanguage = DuoCurtainLanguage.Chinese;
        TMP_FontAsset shipped = Resources.Load<TMP_FontAsset>(CjkUiFontUtility.DefaultResourcesFontPath);
        Log.AppendLine("[probe] Resources font = " + (shipped != null
            ? shipped.name + " family=" + shipped.faceInfo.familyName + " chars=" + shipped.characterTable.Count +
              " pages=" + shipped.atlasTextures.Length + " source=" + (shipped.sourceFontFile != null ? shipped.sourceFontFile.name : "NULL")
            : "NULL (Resources.Load failed)"));

        yield return Frames(40);
        BootWorldStateController boot = BootWorldStateController.Active;
        boot.SetListenForAnyInput(false);
        yield return Shot("1_title");

        Call(boot, "HandleSettingsPressed");
        yield return Frames(10);
        yield return Shot("2_settings");
        Call(boot, "HandleSettingsPressed");

        boot.EnterGameplayImmediate();
        yield return Frames(20);
        player = FindFirstObjectByType<PlayerControl>();
        forceOutside = true;
        yield return Frames(4);
        yield return Shot("3_hud_outside_warning");
        forceOutside = false;

        PauseManager pause = FindFirstObjectByType<PauseManager>();
        pause.SetPaused(true);
        yield return new WaitForSecondsRealtime(0.9f);
        yield return Shot("4_pause");
        pause.SetPaused(false);
        yield return new WaitForSecondsRealtime(0.6f);

        FusionGameModeController mode = FindFirstObjectByType<FusionGameModeController>();
        mode.SetMode(FusionGameModeController.GameMode.Management);
        yield return new WaitForSecondsRealtime(1.6f);
        mode.HandleShopItemClicked(0);
        yield return Frames(4);
        yield return Shot("5_shop_confirm");
        string poor = (string)Call(mode, "GetCannotAffordText", mode.shopItems[Mathf.Min(1, mode.shopItems.Count - 1)]);
        Call(mode, "SetConfirmationText", poor);
        yield return Frames(2);
        yield return Shot("6_shop_cannot_afford");

        mode.SetMode(FusionGameModeController.GameMode.Player);
        yield return new WaitForSecondsRealtime(0.8f);
        FusionSanityController.Active.DrainSanity(99999f);
        yield return new WaitForSecondsRealtime(1.6f);
        yield return Shot("7_death");

        TMP_FontAsset after = Resources.Load<TMP_FontAsset>(CjkUiFontUtility.DefaultResourcesFontPath);
        Log.AppendLine("[probe] after run: chars=" + (after != null ? after.characterTable.Count + " pages=" + after.atlasTextures.Length : "NULL"));
        File.WriteAllText(Path.Combine(outDir, "texts.tsv"), rows.ToString());
        File.WriteAllText(Path.Combine(outDir, "probe.log"), Log.ToString());
        File.WriteAllText(Path.Combine(outDir, "DONE"), "ok");
        Application.Quit(0);
    }

    // The game recomputes this flag every frame, so force it just before its LateUpdate/warning refresh is drawn.
    private void LateUpdate()
    {
        if (!forceOutside || player == null) return;
        typeof(PlayerControl).GetField("playerIsOutsideRuntimeRoom", Any).SetValue(player, true);
        typeof(PlayerControl).GetField("playerInputEnabled", Any).SetValue(player, true);
        Call(player, "UpdateOutdoorWarningVisual");
    }

    private static object Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Any).Invoke(target, args);

    private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    private IEnumerator Shot(string step)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(outDir, step + ".png"), shot.EncodeToPNG());
        Destroy(shot);
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(x => x.name))
        {
            string text = t.text ?? string.Empty;
            if (string.IsNullOrWhiteSpace(text)) continue;
            string parsed = t.GetParsedText();
            text = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", string.Empty);
            int missing = 0;
            for (int i = 0; i < text.Length; i++)
                if (!char.IsWhiteSpace(text[i]) && (i >= parsed.Length || parsed[i] != text[i])) missing++;
            Rect r = t.rectTransform.rect;
            Bounds b = t.textBounds;
            float glyphMin = float.MaxValue, glyphMax = float.MinValue;
            for (int i = 0; i < t.textInfo.characterCount; i++)
            {
                TMP_CharacterInfo c = t.textInfo.characterInfo[i];
                if (!c.isVisible) continue;
                glyphMin = Mathf.Min(glyphMin, c.bottomLeft.y); glyphMax = Mathf.Max(glyphMax, c.topLeft.y);
            }
            rows.AppendLine(string.Join("\t", step, t.name, text, t.font != null ? t.font.name : "null", parsed, missing,
                t.font != null ? t.font.atlasTextures.Length : 0, F(t.fontSize), F(r.width), F(r.height), F(t.preferredWidth), F(t.preferredHeight),
                t.isTextOverflowing || t.preferredWidth > r.width + 0.5f || t.preferredHeight > r.height + 0.5f ? "YES" : "no", F(glyphMin), F(glyphMax), F(b.center.y - r.center.y)));
        }
    }

    private static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
}
