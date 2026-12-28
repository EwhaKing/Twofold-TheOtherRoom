using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 그림 속 글자 번역용. 언어별 스프라이트로 교체
/// Image 또는 SpriteRenderer에 붙임. 비워둔 언어는 한국어 스프라이트를 씀
/// </summary>
[DisallowMultipleComponent]
public class LocalizedSprite : MonoBehaviour
{
    [SerializeField] Sprite korean;
    [SerializeField] Sprite english;
    [SerializeField] Sprite japanese;

    Image _image;
    SpriteRenderer _renderer;

    void Awake()
    {
        _image = GetComponent<Image>();
        _renderer = GetComponent<SpriteRenderer>();

        // 한국어 칸을 비워두면 지금 붙어 있는 그림을 한국어로 씀
        if (korean == null)
            korean = _image != null ? _image.sprite : _renderer != null ? _renderer.sprite : null;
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
        Sprite sprite = Localization.Current switch
        {
            Language.English  => english,
            Language.Japanese => japanese,
            _                 => korean,
        };
        if (sprite == null) sprite = korean;
        if (sprite == null) return;

        if (_image != null) _image.sprite = sprite;
        if (_renderer != null) _renderer.sprite = sprite;
    }
}
