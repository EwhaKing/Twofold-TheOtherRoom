using System.Collections.Generic;
using UnityEngine;

/// 인트로 나레이션 더빙과 자막을 재생.
///
/// 그리기만 담당하고 진행 시점은 밖에서 결정. 구동은 IntroSequencer 담당.
/// Begin → ApplyTime(경과, 일시정지) → Finish 순서로 호출.
///
/// 자막은 매 프레임 시각으로 다시 뽑고, 오디오는 시계로 평가할 수 없어 어긋난 만큼만 되감음.
public class IntroNarration : MonoBehaviour
{
    /// 자막 키. 01부터 번호 순서대로, 다음 번호가 표에 없을 때까지 읽음
    private const string KeyPrefix = "intro.narration.";

    /// 자막 한 줄. 시각은 나레이션 시작 기준.
    private struct Line
    {
        public float start;
        public string text;
    }

    [Header("References")]
    private AudioSource source;

    [Tooltip("더빙 클립. 0 한국어, 1 영어, 2 일본어 (Language enum 순서). Preload Audio Data 켤 것")]
    [SerializeField] private AudioClip[] clips;

    /// 재생할 클립. Begin과 언어 변경 시 현재 언어로 갱신
    private AudioClip clip;

    /// Begin ~ Finish 사이. 인트로가 끝난 뒤 언어를 바꿔도 공용 소스를 건드리지 않도록
    private bool _active;

    /// 씬 공용 자막. Begin에서 연결
    private NoticeSubtitle subtitle;

    /// 시계와 오디오가 이만큼 벌어지면 되감음. 매 프레임 맞추면 소리가 끊김
    private const float MaxDrift = 0.25f;

    /// 이 구간에 들어오면 다시 재생하지 않음. 시계가 조금 뒤처졌을 때 끝말이 두 번 나오는 것 방지
    private const float NoRestartTail = 1f;

    /// 현재 언어의 자막. 문장과 시각 모두 LocalizationTable.csv 에서 읽음 (*_time 열, 위에서 아래로 갈수록 커야 함)
    /// 마지막 줄은 클립 끝까지 유지. 언어나 표가 바뀌면 비우고 다시 읽음
    private List<Line> _lines;

    private bool _hasSubtitle;

    private bool _hasAudio;

    /// 현재 언어의 클립. 비어 있으면 한국어
    private AudioClip CurrentClip
    {
        get
        {
            AudioClip current = clips[(int)Localization.Current];
            return current != null ? current : clips[0];
        }
    }

    /// 더빙 길이(초). 인트로 예산 검사용.
    public float Length
    {
        get
        {
            AudioClip current = CurrentClip;
            return current != null ? current.length : 0f;
        }
    }

    private void OnEnable()
    {
        Localization.LanguageChanged += OnLanguageChanged;
        _lines = null;
    }

    private void OnDisable()
    {
        Localization.LanguageChanged -= OnLanguageChanged;
    }

    // ---------- 외부 구동 (IntroSequencer) ----------

    /// 참조를 확인하고 시작 상태로 전환. 아직 소리는 안 냄.
    public void Begin()
    {
        if (SoundManager.Instance != null)
        {
            source = SoundManager.Instance.NarrationSource;
        }
        clip         = CurrentClip;
        _active      = true;
        subtitle     = NoticeSubtitle.Instance;
        _hasSubtitle = subtitle != null;
        _hasAudio    = source != null && clip != null;

        if (!_hasSubtitle)
            Debug.LogError("[Intro] 씬에 NoticeCanvas 없음 — 자막 없이 진행", this);

        if (!_hasAudio)
            Debug.LogWarning($"[Intro] 더빙 없이 자막만 재생 — " +
                             $"SoundManager: {SoundManager.Instance != null}, clip: {clip != null}", this);

        if (_hasAudio)
        {
            source.clip         = clip;
            source.playOnAwake  = false;
            source.loop         = false;
            source.spatialBlend = 0f;   // 나레이션은 위치 없음. 임포터의 3D 기본값 무시

            source.Stop();
        }

        SetSubtitle(string.Empty);
    }

    /// 나레이션 시작 기준 경과 시각을 넣으면 자막과 오디오에 반영. 음수면 아직 시작 전.
    public void ApplyTime(float seconds, bool paused)
    {
        if (_hasSubtitle) ApplySubtitle(seconds);
        if (_hasAudio) ApplyAudio(seconds, paused);
    }

    /// 소리와 자막을 끔.
    public void Finish()
    {
        _active = false;
        if (_hasAudio) source.Stop();
        SetSubtitle(string.Empty);
    }

    // ---------- 내부 ----------

    private void ApplySubtitle(float seconds)
    {
        if (_lines == null) LoadLines();

        string text = string.Empty;

        foreach (var line in _lines)
        {
            if (seconds < line.start) break;
            text = line.text;
        }

        SetSubtitle(text);
    }

    private void OnLanguageChanged()
    {
        _lines = null;

        AudioClip next = CurrentClip;
        if (!_active || !_hasAudio || next == clip) return;

        // 멈춰두면 다음 ApplyAudio 가 시계 위치에서 새 클립을 재생
        source.Stop();
        clip        = next;
        source.clip = next;
    }

    private void LoadLines()
    {
        _lines = new List<Line>();

        for (int i = 1; Localization.HasKey($"{KeyPrefix}{i:00}"); i++)
        {
            string key = $"{KeyPrefix}{i:00}";
            float start = Localization.GetTime(key, -1f);

            if (start < 0f)
            {
                Debug.LogWarning($"[Intro] {key} 의 시각 칸이 비어 있음 — 이 자막은 건너뜀", this);
                continue;
            }

            _lines.Add(new Line { start = start, text = Localization.Get(key) });
        }

        if (_lines.Count == 0)
            Debug.LogError($"[Intro] LocalizationTable.csv 에 {KeyPrefix}01 자막 없음", this);
    }

    private void SetSubtitle(string text)
    {
        if (!_hasSubtitle) return;

        subtitle.Set(text);
    }

    private void ApplyAudio(float seconds, bool paused)
    {
        // 시작 전 · 재생 끝난 뒤
        if (seconds < 0f || seconds >= clip.length)
        {
            if (source.isPlaying) source.Stop();
            return;
        }

        if (paused)
        {
            if (source.isPlaying) source.Pause();
            return;
        }

        // 첫 재생 · 일시정지 해제 · 방금 멈춘 상태. 어느 쪽이든 시계 위치에서 다시 시작
        if (!source.isPlaying)
        {
            if (seconds > clip.length - NoRestartTail) return;

            source.time = seconds;
            source.Play();
            return;
        }

        // 프레임 스톨로 시계가 앞서 나간 만큼만 따라잡음
        if (Mathf.Abs(source.time - seconds) > MaxDrift)
            source.time = seconds;
    }
}
