using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Localization 메뉴
/// - LocalizedText 붙이기: 표의 한국어 원문과 같은 TMP 텍스트에 LocalizedText 추가
/// - 폰트용 글자 목록: Font Asset Creator의 "Characters from File"에 넣을 txt
/// - 누락 글자 검사: 표의 글자 중 폰트 에셋(Fallback 포함)에 없는 것
/// - 언어 미리보기: 플레이 중 언어 전환
/// </summary>
public static class LocalizationTools
{
    const string Menu = "Tools/Localization/";
    const string TablePath = "Assets/Localization/Resources/LocalizationTable.csv";
    const string CharsetDir = "Assets/Localization/Charsets";
    const string HangulFile = CharsetDir + "/ksx1001_hangul.txt";
    const string PrefabRoot = "Assets/Prefabs";

    #region LocalizedText 붙이기

    [MenuItem(Menu + "LocalizedText 붙이기/미리보기 (열린 씬 + 프리팹, 변경 없음)", priority = 0)]
    static void PreviewAttach() => AttachAll(apply: false);

    [MenuItem(Menu + "LocalizedText 붙이기/열린 씬에 적용", priority = 1)]
    static void AttachScenes()
    {
        int count = 0;
        var log = new StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;

            int added = 0;
            foreach (var root in scene.GetRootGameObjects())
                added += AttachInHierarchy(root, scene.name, apply: true, log);

            if (added > 0) EditorSceneManager.MarkSceneDirty(scene);
            count += added;
        }
        Report("열린 씬", count, log, apply: true);
    }

    // 메뉴 이름에 '/'를 쓰면 하위 메뉴가 되므로 경로는 대화상자에만 표시
    [MenuItem(Menu + "LocalizedText 붙이기/모든 프리팹에 적용", priority = 2)]
    static void AttachPrefabs()
    {
        if (!EditorUtility.DisplayDialog("LocalizedText 붙이기",
                $"{PrefabRoot} 아래 프리팹을 열어 LocalizedText를 추가하고 저장합니다.\n먼저 '미리보기'로 확인하는 걸 권장합니다.",
                "진행", "취소"))
            return;

        var log = new StringBuilder();
        int count = ForEachPrefab((root, path) => AttachInHierarchy(root, path, apply: true, log), save: true);
        Report("프리팹", count, log, apply: true);
    }

    static void AttachAll(bool apply)
    {
        var log = new StringBuilder();
        int count = 0;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (var root in scene.GetRootGameObjects())
                count += AttachInHierarchy(root, scene.name, apply, log);
        }
        count += ForEachPrefab((root, path) => AttachInHierarchy(root, path, apply, log), save: apply);

        Report("열린 씬 + 프리팹", count, log, apply);
    }

    /// <summary>
    /// 표에 있는 한국어 원문과 같은 TMP에 LocalizedText 추가 (key는 비워둠 — 원문으로 찾음)
    /// 다른 프리팹에서 온 오브젝트는 그 프리팹 차례에 처리하므로 건너뜀
    /// </summary>
    static int AttachInHierarchy(GameObject root, string context, bool apply, StringBuilder log)
    {
        int count = 0;
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            var go = text.gameObject;
            if (PrefabUtility.IsPartOfPrefabInstance(go)) continue;
            if (go.GetComponent<LocalizedText>() != null) continue;

            string key = Localization.FindKey(text.text);
            if (key == null) continue;

            log.AppendLine($"  {context} :: {PathOf(go.transform)}  →  {key}");
            if (apply)
            {
                if (go.scene.IsValid() && !EditorSceneManager.IsPreviewScene(go.scene))
                    Undo.AddComponent<LocalizedText>(go);
                else
                    go.AddComponent<LocalizedText>();
            }
            count++;
        }
        return count;
    }

    static int ForEachPrefab(System.Func<GameObject, string, int> action, bool save)
    {
        int total = 0;
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot });
        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (EditorUtility.DisplayCancelableProgressBar("Localization", path, (float)i / guids.Length))
                    break;

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int n = action(root, path);
                    if (n > 0 && save) PrefabUtility.SaveAsPrefabAsset(root, path);
                    total += n;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        return total;
    }

    static void Report(string where, int count, StringBuilder log, bool apply)
    {
        string verb = apply ? "추가함" : "추가 예정 (미리보기)";
        Debug.Log($"[Localization] {where}: LocalizedText {count}개 {verb}\n{log}");
        if (apply && count > 0 && where.Contains("씬"))
            Debug.Log("[Localization] 씬은 직접 저장해야 반영됩니다 (Ctrl+S)");
    }

    static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent) parts.Add(t.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    #endregion

    #region 폰트용 글자 목록

    [MenuItem(Menu + "폰트용 글자 목록 만들기", priority = 20)]
    static void ExportCharsets()
    {
        var rows = LoadTable(out int ko, out int en, out int ja);
        if (rows == null) return;

        // 한글 폰트: ASCII + 자모 + 완성형 2,350자 + 부호 + 표의 ko/en 글자
        var korean = new SortedSet<char>();
        AddRange(korean, 0x20, 0x7E);
        AddRange(korean, 0x3131, 0x3163);
        AddString(korean, "…·※~‘’“”「」『』【】〈〉《》→←↑↓○●□■△▲☆★♪");
        if (File.Exists(HangulFile)) AddString(korean, File.ReadAllText(HangulFile));
        else Debug.LogWarning($"[Localization] {HangulFile} 없음 — 완성형 2,350자 빠짐");
        foreach (var row in rows) { AddString(korean, Cell(row, ko)); AddString(korean, Cell(row, en)); }

        // 일본어 폰트: 가나 전체 + 일본어 부호·전각 + 표의 ja 글자 중 한글 폰트에 없는 것
        var japanese = new SortedSet<char>();
        // 일본어 부호 — U+3000 블록을 통째로 넣으면 대부분 폰트에 없는 희귀 기호(〖〗, 쑤저우 숫자 등)까지 들어가므로 골라 넣음
        AddString(japanese, "　、。〃々〆〇〈〉《》「」『』【】〒〓〔〕〜〝〟");
        AddRange(japanese, 0x3041, 0x3096);   // 히라가나
        AddRange(japanese, 0x309B, 0x309E);   // ゛゜ゝゞ
        AddRange(japanese, 0x30A1, 0x30FE);   // 가타카나, ・, ー, ヽヾ
        AddRange(japanese, 0xFF01, 0xFF5E);   // 전각 영숫자·기호
        foreach (var row in rows) AddString(japanese, Cell(row, ja));
        japanese.ExceptWith(korean);

        Directory.CreateDirectory(CharsetDir);
        string koPath = CharsetDir + "/charset_ko.txt";
        string jaPath = CharsetDir + "/charset_ja.txt";
        File.WriteAllText(koPath, new string(korean.ToArray()), new UTF8Encoding(false));
        File.WriteAllText(jaPath, new string(japanese.ToArray()), new UTF8Encoding(false));
        AssetDatabase.Refresh();

        int kanji = japanese.Count(c => c >= 0x4E00 && c <= 0x9FFF);
        Debug.Log($"[Localization] 글자 목록 저장\n" +
                  $"  {koPath}: {korean.Count}자\n" +
                  $"  {jaPath}: {japanese.Count}자 (그중 한자 {kanji}자)\n" +
                  "Font Asset Creator → Character Set: Characters from File 에 넣으세요");
    }

    static void AddRange(ISet<char> set, int from, int to)
    {
        for (int c = from; c <= to; c++) set.Add((char)c);
    }

    static void AddString(ISet<char> set, string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        foreach (char c in s)
            if (!char.IsControl(c)) set.Add(c);
    }

    #endregion

    #region 누락 글자 검사

    [MenuItem(Menu + "누락 글자 검사 (선택한 폰트 에셋)", priority = 21)]
    static void CheckMissingGlyphs()
    {
        var font = Selection.activeObject as TMP_FontAsset;
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            Debug.LogWarning("[Localization] Project 창에서 TMP 폰트 에셋을 선택하고 실행하세요");
            return;
        }

        var rows = LoadTable(out int ko, out int en, out int ja);
        if (rows == null) return;

        int keyCol = rows.Count > 0 ? rows[0].IndexOf("key") : -1;
        var columns = new[] { ("ko", ko), ("en", en), ("ja", ja) };

        // 글자 → 쓰는 키들
        var missing = new SortedDictionary<char, SortedSet<string>>();
        for (int r = 1; r < rows.Count; r++)
        {
            string key = Cell(rows[r], keyCol);
            if (key.Length == 0 || key.StartsWith("#")) continue;

            foreach (var (lang, col) in columns)
            {
                foreach (char c in StripTags(Cell(rows[r], col)))
                {
                    if (char.IsWhiteSpace(c) || char.IsControl(c)) continue;
                    if (font.HasCharacter(c, true, false)) continue;

                    if (!missing.TryGetValue(c, out var keys)) missing[c] = keys = new SortedSet<string>();
                    keys.Add($"{key}({lang})");
                }
            }
        }

        if (missing.Count == 0)
        {
            Debug.Log($"[Localization] {font.name} (Fallback 포함): 누락 글자 없음");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"[Localization] {font.name} (Fallback 포함): 누락 {missing.Count}자 — 네모로 보임");
        sb.AppendLine($"  글자: {new string(missing.Keys.ToArray())}");
        foreach (var pair in missing.Take(60))
            sb.AppendLine($"  '{pair.Key}' (U+{(int)pair.Key:X4}) ← {string.Join(", ", pair.Value.Take(4))}");
        if (font.atlasPopulationMode == AtlasPopulationMode.Dynamic)
            sb.AppendLine("  * Dynamic 폰트는 아직 만들지 않은 글자도 누락으로 나옵니다. Static으로 만든 뒤 다시 검사하세요");
        Debug.LogWarning(sb.ToString());
    }

    /// <b>, <size=55> 같은 TMP 태그 제거
    static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", string.Empty);

    #endregion

    #region 언어 미리보기

    [MenuItem(Menu + "언어 미리보기 (플레이 중)/한국어", priority = 40)]
    static void PreviewKorean() => SetLanguage(Language.Korean);

    [MenuItem(Menu + "언어 미리보기 (플레이 중)/English", priority = 41)]
    static void PreviewEnglish() => SetLanguage(Language.English);

    [MenuItem(Menu + "언어 미리보기 (플레이 중)/日本語", priority = 42)]
    static void PreviewJapanese() => SetLanguage(Language.Japanese);

    [MenuItem(Menu + "언어 미리보기 (플레이 중)/한국어", true)]
    [MenuItem(Menu + "언어 미리보기 (플레이 중)/English", true)]
    [MenuItem(Menu + "언어 미리보기 (플레이 중)/日本語", true)]
    static bool CanPreview() => Application.isPlaying;

    static void SetLanguage(Language language)
    {
        var data = GameSettings.Current;
        data.language = language;
        GameSettings.Commit(data);
    }

    #endregion

    #region 표 읽기

    static List<List<string>> LoadTable(out int ko, out int en, out int ja)
    {
        ko = en = ja = -1;
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(TablePath);
        if (asset == null)
        {
            Debug.LogError($"[Localization] {TablePath} 없음");
            return null;
        }

        var rows = LocalizationCsv.Parse(asset.text);
        if (rows.Count == 0) return rows;

        ko = rows[0].IndexOf("ko");
        en = rows[0].IndexOf("en");
        ja = rows[0].IndexOf("ja");
        return rows;
    }

    static string Cell(List<string> row, int col) =>
        col >= 0 && col < row.Count ? row[col] : string.Empty;

    #endregion
}

/// CSV를 저장하면 플레이 중에도 바로 다시 읽음
class LocalizationTableWatcher : AssetPostprocessor
{
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        foreach (string path in imported)
        {
            if (path.EndsWith("LocalizationTable.csv"))
            {
                Localization.Reload();
                return;
            }
        }
    }
}
