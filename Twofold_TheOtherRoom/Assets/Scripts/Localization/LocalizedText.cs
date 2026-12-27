using TMPro;
using UnityEngine;

/// <summary>
/// 씬/프리팹에 고정으로 적힌 TMP 텍스트 번역
/// - 한국어: 인스펙터에 적힌 원문 그대로 (줄바꿈·배치 유지)
/// - 그 외: 표의 해당 언어 문장
///
/// 키 찾는 법
/// - key 비움(기본): 처음 켜질 때 적혀 있는 한국어 원문으로 표에서 찾음.
///   못 찾으면 코드가 넣은 텍스트로 보고 손대지 않음
/// - key 지정: 원문과 상관없이 그 키를 씀. 코드가 건드리지 않는 텍스트에만 쓸 것
///
/// 코드가 이 텍스트를 다른 내용으로 바꾸면 그 뒤로는 손대지 않음 (코드 쪽이 우선)
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("비워두면 인스펙터에 적힌 한국어 원문으로 LocalizationTable.csv에서 찾음 (권장)")]
    [SerializeField] string key;

    TMP_Text _text;
    string _original;   // 처음 켜질 때 적혀 있던 원문
    string _key;        // 실제로 쓰는 키. null이면 번역 안 함
    string _applied;    // 마지막으로 넣은 문장. 이것과 다르면 코드가 바꾼 것

    void Awake()
    {
        _text = GetComponent<TMP_Text>();
        _original = _text.text;
        _applied = _original;
        _key = string.IsNullOrEmpty(key) ? Localization.FindKey(_original) : key;
    }

    void OnEnable()
    {
        Localization.LanguageChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Localization.LanguageChanged -= Refresh;
    }

    public void Refresh()
    {
        if (_text == null || _key == null) return;
        if (_text.text != _applied) return;   // 코드가 바꿨으면 양보

        string next = Localization.Current == Language.Korean ? _original : Localization.Get(_key);

        _applied = next;
        if (_text.text != next) _text.text = next;
    }
}
