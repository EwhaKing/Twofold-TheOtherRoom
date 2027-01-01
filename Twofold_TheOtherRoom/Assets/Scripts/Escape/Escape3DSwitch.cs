using UnityEngine;

/// <summary>탈출 방 3D 스위치. E로 누르면 잠깐 켜지고, 2D와 동시에 누르면 켜진 채 유지</summary>
public class Escape3DSwitch : MonoBehaviour, IInteractable
{
    [Header("눌림")]
    [SerializeField, Min(0f)] private float pressDepth = 0.06f;
    [SerializeField, Min(0.01f)] private float pressDuration = 0.1f;

    [Header("켜짐")]
    [Tooltip("발광색을 바꿀 버튼. 머티리얼의 Emission이 켜져 있어야 함")]
    [SerializeField] private Renderer buttonRenderer;
    [SerializeField, ColorUsage(false, true)] private Color onEmission = new Color(2f, 0.1f, 0.1f);

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private readonly CoopPuzzleLink<EscapePuzzle> _puzzle = new();

    private Material _material;
    private Color _offEmission;
    private Vector3 _releasedPosition;
    private float _pressAmount;

    private void Awake()
    {
        if (buttonRenderer == null) buttonRenderer = GetComponent<Renderer>();
        if (buttonRenderer == null)
        {
            Debug.LogError($"[{nameof(Escape3DSwitch)}] 버튼 Renderer 연결 안 됨", this);
            enabled = false;
            return;
        }

        _material = buttonRenderer.material;
        _offEmission = _material.GetColor(EmissionColorId);
        _releasedPosition = transform.localPosition;
    }

    private void OnDestroy()
    {
        if (_material != null) Destroy(_material);
    }

    private void Update()
    {
        bool on = _puzzle.TryGet(out EscapePuzzle puzzle) && puzzle.IsSwitchOn(PuzzleDimension.ThreeD);
        float target = on ? 1f : 0f;
        if (Mathf.Approximately(_pressAmount, target)) return;

        _pressAmount = Mathf.MoveTowards(_pressAmount, target, Time.deltaTime / pressDuration);

        transform.localPosition = _releasedPosition + Vector3.down * (pressDepth * _pressAmount);
        _material.SetColor(EmissionColorId, Color.Lerp(_offEmission, onEmission, _pressAmount));
    }

    public void Interact()
    {
        if (!_puzzle.TryGet(out EscapePuzzle puzzle)) return;
        if (!puzzle.SwitchesVisible || puzzle.SwitchDone) return;

        puzzle.PressSwitch(PuzzleDimension.ThreeD);

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(SFXType.RoomMove);
    }
}
