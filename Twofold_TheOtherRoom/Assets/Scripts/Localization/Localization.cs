using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;


/// 번역 조회. 표는 Assets/Localization/Resources/LocalizationTable.csv (key,ko,en,ja,note,ko_time,en_time,ja_time)
/// *_time 열은 나레이션 자막의 언어별 시작 시각(초). 나머지 줄은 비워둠
///
/// 사용 예시)
/// label.text = Localization.Get("ui.settings.title");          // 키로 조회
/// label.text = Localization.Get("ui.pause.pausedBy", name);    // {0} 자리 채우기
/// label.text = Localization.Translate(serializedKoreanText);    // 키 또는 한국어 원문으로 조회
/// Localization.LanguageChanged += Refresh;                     // 언어 확정 시 알림. OnDestroy에서 해제

public static class Localization
{
    const string TableResource = "LocalizationTable";

    /// 언어별 CSV 열 이름. Language enum 순서와 같아야 함
    static readonly string[] Columns = { "ko", "en", "ja" };

    /// 현재 언어. GameSettings 확정값을 그대로 따름
    public static Language Current => GameSettings.Current.language;

    /// 언어가 실제로 바뀌었을 때만 발생. 구독 측 OnDestroy에서 해제 필수
    public static event Action LanguageChanged;

    // key → 언어별 문장 (Columns 순서)
    static Dictionary<string, string[]> _byKey;

    // key → 언어별 시작 시각(초) (Columns 순서). 빈 칸은 null. 시각이 하나라도 적힌 줄만 들어감
    static Dictionary<string, float?[]> _timesByKey;

    // 공백 제거한 한국어 원문 → key. 인스펙터에 한국어로 적힌 문자열용
    static Dictionary<string, string> _keyByKorean;

    static Language? _notified;
    static readonly HashSet<string> _warned = new HashSet<string>();

    #region Entry Point

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // 도메인 리로드를 끈 경우 대비
        _byKey = null;
        _keyByKorean = null;
        _notified = null;
        _warned.Clear();
        LanguageChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        GameSettings.Changed -= OnSettingsChanged;
        GameSettings.Changed += OnSettingsChanged;
    }

    static void OnSettingsChanged(SettingsData data)
    {
        if (_notified == data.language) return;

        bool first = _notified == null;
        _notified = data.language;

        // 시작 시 첫 알림은 언어가 바뀐 게 아니므로 생략
        if (!first) LanguageChanged?.Invoke();
    }

    /// 표 다시 읽기. 에디터에서 CSV 저장 시 자동 호출 (LocalizationTableWatcher)
    public static void Reload()
    {
        _byKey = null;
        _keyByKorean = null;
        _warned.Clear();
        LanguageChanged?.Invoke();
    }

    #endregion

    #region Lookup

    /// 키로 조회. 현재 언어 칸이 비어 있으면 한국어, 키가 없으면 키 그대로
    public static string Get(string key, params object[] args)
    {
        if (string.IsNullOrEmpty(key)) return string.Empty;
        EnsureLoaded();

        string text;
        if (_byKey.TryGetValue(key, out var row))
        {
            text = row[(int)Current];
            if (string.IsNullOrEmpty(text)) text = row[0];
        }
        else
        {
            WarnOnce($"[Localization] 없는 키: {key}");
            text = key;
        }

        return args == null || args.Length == 0 ? text : Format(key, text, args);
    }


    /// 키 또는 한국어 원문을 현재 언어로 바꿈. 둘 다 표에 없으면 받은 그대로.
    /// 한국어 원문은 공백·줄바꿈을 무시하고 비교함 ("물체이동" = "물체 이동")
    /// 한국어일 땐 받은 문자열을 그대로 돌려줌 — 기존 줄바꿈/배치 유지

    public static string Translate(string textOrKey)
    {
        if (string.IsNullOrEmpty(textOrKey)) return textOrKey;
        if (Current == Language.Korean) return textOrKey;

        string key = FindKey(textOrKey);
        return key != null ? Get(key) : textOrKey;
    }

    /// 키 또는 한국어 원문에 해당하는 키. 없으면 null
    public static string FindKey(string textOrKey)
    {
        if (string.IsNullOrEmpty(textOrKey)) return null;
        EnsureLoaded();

        if (_byKey.ContainsKey(textOrKey)) return textOrKey;
        return _keyByKorean.TryGetValue(Normalize(textOrKey), out var key) ? key : null;
    }

    /// 키에 적힌 현재 언어의 시작 시각(초). 비어 있으면 한국어 시각, 그것도 없으면 fallback
    public static float GetTime(string key, float fallback)
    {
        if (string.IsNullOrEmpty(key)) return fallback;
        EnsureLoaded();
        if (!_timesByKey.TryGetValue(key, out var times)) return fallback;

        return times[(int)Current] ?? times[0] ?? fallback;
    }

    public static bool HasKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        EnsureLoaded();
        return _byKey.ContainsKey(key);
    }

    static string Format(string key, string text, object[] args)
    {
        try
        {
            return string.Format(text, args);
        }
        catch (FormatException)
        {
            WarnOnce($"[Localization] {{0}} 자리 형식 오류: {key} ({Current})");
            return text;
        }
    }

    /// 비교용. 공백·줄바꿈 제거
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
            if (!char.IsWhiteSpace(c)) sb.Append(c);
        return sb.ToString();
    }

    static void WarnOnce(string message)
    {
        if (_warned.Add(message)) Debug.LogWarning(message);
    }

    #endregion

    #region Load

    static void EnsureLoaded()
    {
        if (_byKey != null) return;

        _byKey = new Dictionary<string, string[]>();
        _keyByKorean = new Dictionary<string, string>();
        _timesByKey = new Dictionary<string, float?[]>();

        var asset = Resources.Load<TextAsset>(TableResource);
        if (asset == null)
        {
            Debug.LogError($"[Localization] Resources/{TableResource}.csv 없음");
            return;
        }

        var rows = LocalizationCsv.Parse(asset.text);
        if (rows.Count == 0) return;

        // 헤더로 열 위치 찾기 — 열 순서가 바뀌어도 동작
        var header = rows[0];
        int keyCol = header.IndexOf("key");
        var langCols = new int[Columns.Length];
        for (int i = 0; i < Columns.Length; i++)
            langCols[i] = header.IndexOf(Columns[i]);

        var timeCols = new int[Columns.Length];
        for (int i = 0; i < Columns.Length; i++)
            timeCols[i] = header.IndexOf(Columns[i] + "_time");

        if (keyCol < 0 || langCols[0] < 0)
        {
            Debug.LogError("[Localization] CSV 헤더에 key, ko 열이 필요함");
            return;
        }

        for (int r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            string key = Cell(row, keyCol).Trim();
            if (key.Length == 0 || key.StartsWith("#")) continue;   // 빈 줄, 주석 줄

            var texts = new string[Columns.Length];
            for (int i = 0; i < Columns.Length; i++)
                texts[i] = Cell(row, langCols[i]);

            if (_byKey.ContainsKey(key))
                Debug.LogWarning($"[Localization] 중복 키: {key} ({r + 1}번째 줄)");
            _byKey[key] = texts;
            LoadTimes(key, row, timeCols);

            string ko = Normalize(texts[0]);
            if (ko.Length > 0 && !_keyByKorean.ContainsKey(ko))
                _keyByKorean[ko] = key;
        }
    }

    static void LoadTimes(string key, List<string> row, int[] timeCols)
    {
        float?[] times = null;

        for (int i = 0; i < timeCols.Length; i++)
        {
            string cell = Cell(row, timeCols[i]).Trim();
            if (cell.Length == 0) continue;

            if (!float.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds))
            {
                Debug.LogWarning($"[Localization] 시각은 숫자만 적을 것: {key} {Columns[i]}_time = {cell}");
                continue;
            }

            times ??= new float?[Columns.Length];
            times[i] = seconds;
        }

        if (times != null) _timesByKey[key] = times;
    }

    static string Cell(List<string> row, int col) =>
        col >= 0 && col < row.Count ? row[col] : string.Empty;

    #endregion
}
