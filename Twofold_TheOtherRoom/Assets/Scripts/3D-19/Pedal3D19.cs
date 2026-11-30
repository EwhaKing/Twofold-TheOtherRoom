using UnityEngine;

/// <summary>
/// 페달 하나의 눌림 연출. 액셀·브레이크에 각각 하나씩.
/// Held 동안 부드럽게 끝까지 내려가 멈춰 있고, 떼면 부드럽게 올라옴.
/// 네트워크 코드 없음. Held는 CarPedals3D19가 켜고 끔.
/// </summary>
public class Pedal3D19 : MonoBehaviour
{
    [Header("판정")]
    [Tooltip("클릭 판정 콜라이더. 비우면 이 오브젝트의 Collider")]
    [SerializeField] private Collider clickCollider;

    [Header("회전")]
    [Tooltip("회전시킬 축 오브젝트. 비우면 이 오브젝트")]
    [SerializeField] private Transform pivot;

    [Tooltip("pivot 로컬 기준 회전축")]
    [SerializeField] private Vector3 localAxis = Vector3.forward;

    [Tooltip("끝까지 눌렸을 때 회전 각도. 방향이 반대면 부호를 바꿀 것")]
    [SerializeField] private float pressedAngle = 20f;

    [Tooltip("끝까지 내려가는 데 걸리는 시간 (초)")]
    [SerializeField, Min(0.01f)] private float pressDuration = 0.15f;

    [Tooltip("원래 자리로 올라오는 데 걸리는 시간 (초)")]
    [SerializeField, Min(0.01f)] private float releaseDuration = 0.25f;

    /// 밟고 있는지. 연동 퍼즐로 보내는 값
    public bool Held { get; set; }

    public Collider ClickCollider => clickCollider;

    private Quaternion restRotation;
    private float amount;   // 0 = 원위치, 1 = 끝까지 눌림

    private void Awake()
    {
        if (pivot == null) pivot = transform;
        if (clickCollider == null) clickCollider = GetComponent<Collider>();

        restRotation = pivot.localRotation;
    }

    private void Update()
    {
        float duration = Held ? pressDuration : releaseDuration;
        float target = Held ? 1f : 0f;

        if (Mathf.Approximately(amount, target)) return;

        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / duration);

        float angle = pressedAngle * Mathf.SmoothStep(0f, 1f, amount);
        pivot.localRotation = restRotation * Quaternion.AngleAxis(angle, localAxis);
    }
}
