using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 3D-19 차량 페달. E로 고정 카메라 진입, 좌클릭으로 액셀·브레이크를 밟음.
/// 밟는 상태를 Puzzle19로 매 프레임 전달. 속도 계산은 Puzzle19가 함.
/// 스폰은 3D 씬의 CoopPuzzleSpawner 담당 (페달 입력을 읽는 쪽 = StateAuthority).
/// 나가기는 공통 뒤로가기 버튼만.
/// </summary>
public class CarPedals3D19 : MonoBehaviour, IInteractable, ICloseInspection
{
    [Header("페달")]
    [SerializeField] private Pedal3D19 accelerator;
    [SerializeField] private Pedal3D19 brake;

    [Header("카메라")]
    [Tooltip("페달을 비추는 고정 카메라. 평소엔 꺼 둠")]
    [SerializeField] private Camera viewCamera;

    [Tooltip("비우면 Camera.main")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("페달 클릭 레이 최대 거리")]
    [SerializeField, Min(0.1f)] private float clickDistance = 100f;

    [Header("콜라이더")]
    [Tooltip("E 상호작용 콜라이더. 보기 중엔 꺼서 페달 클릭을 가리지 않게 함. 비우면 이 오브젝트의 Collider")]
    [SerializeField] private Collider interactCollider;

    [Header("플레이어 잠금")]
    [Tooltip("비워 두면 PlayerControlLock이 플레이어 이동과 상호작용을 자동으로 잠금")]
    [SerializeField] private Behaviour[] behavioursToDisable;

    [Header("디버그")]
    [Tooltip("페달 보기 중 Puzzle19 값을 주기적으로 Console에 찍음")]
    [SerializeField] private bool logPuzzleState = true;

    [Tooltip("로그 간격 (초)")]
    [SerializeField, Min(0.05f)] private float logInterval = 0.5f;

    // Puzzle19를 처음 찾은 순간 한 번 로그. 재스폰되면 다시 찍힘
    private readonly CoopPuzzleLink<Puzzle19> puzzle = new(p =>
        Debug.Log($"[{nameof(CarPedals3D19)}] Puzzle19 연결됨 (StateAuthority: {p.Object.HasStateAuthority})"));
    private readonly PlayerControlLock playerControlLock = new PlayerControlLock();
    private readonly PlayerModelHider playerModelHider = new PlayerModelHider();

    private bool isViewing;
    private bool cleared;
    private Pedal3D19 pressedPedal;   // 지금 마우스로 밟고 있는 페달
    private float nextLogTime;


    private void Awake()
    {
        if (interactCollider == null) interactCollider = GetComponent<Collider>();
    }

    private void Start()
    {
        if (playerCamera == null) playerCamera = Camera.main;
        if (viewCamera != null) viewCamera.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (isViewing && !cleared) UpdateMouseInput();

        if (!puzzle.TryGet(out var p)) return;

        // 매 프레임 현재 상태를 그대로 넣음. 누르고 뗄 때만 보내면 한 번 놓쳤을 때 계속 밟힌 채로 남음
        p.SetAccelerator(IsHeld(accelerator));
        p.SetBrake(IsHeld(brake));

        //if (logPuzzleState && isViewing) LogPuzzleState(p);

        if (!cleared && p.Solved) OnSolved();
    }

    // private void LogPuzzleState(Puzzle19 p)
    // {
    //     if (Time.time < nextLogTime) return;
    //     nextLogTime = Time.time + logInterval;

    //     VehicleSpeedStage s = p.ActiveStage;
    //     Debug.Log($"[{nameof(CarPedals3D19)}] 액셀:{IsHeld(accelerator)} 브레이크:{IsHeld(brake)} | " +
    //               $"속도 {p.Speed:F1} (목표 {s.targetMin}~{s.targetMax}) | " +
    //               $"게이지 {p.GaugeFill:P0} | 단계 {p.CurrentStage + 1}/{p.StageCount} | 클리어 {p.Solved}");
    // }

    private static bool IsHeld(Pedal3D19 pedal) => pedal != null && pedal.Held;

    private void OnDisable()
    {
        // 액셀을 밟은 채 꺼지면 차가 계속 가속하므로 반드시 떼고 나감
        if (isViewing) CloseInspection();
        else ReleasePedals();
    }


    #region 보기 진입/종료

    public void Interact()
    {
        if (isViewing) return;

        if (viewCamera == null)
        {
            Debug.LogWarning($"[{nameof(CarPedals3D19)}] View Camera 미연결");
            return;
        }

        isViewing = true;

        playerControlLock.Lock(this, behavioursToDisable, alwaysDisablePlayerInteractor: true);
        playerModelHider.Hide();

        if (playerCamera != null) playerCamera.gameObject.SetActive(false);
        viewCamera.gameObject.SetActive(true);

        // 큰 콜라이더가 페달 클릭 레이를 가리므로 끔
        if (interactCollider != null) interactCollider.enabled = false;

        if (InspectionUIController.Instance != null)
            InspectionUIController.Instance.Show(this);
    }

    /// CommonCanvas 뒤로가기 버튼
    public void CloseInspection()
    {
        if (!isViewing) return;

        isViewing = false;
        ReleasePedals();

        if (InspectionUIController.Instance != null)
            InspectionUIController.Instance.Hide(this);

        if (viewCamera != null) viewCamera.gameObject.SetActive(false);
        if (playerCamera != null) playerCamera.gameObject.SetActive(true);

        if (interactCollider != null) interactCollider.enabled = true;

        playerControlLock.Unlock();
        playerModelHider.Restore();
    }

    #endregion


    #region 페달 입력

    private void UpdateMouseInput()
    {
        // 떼는 순간을 놓쳐도(포커스 이탈 등) 버튼이 안 눌려 있으면 뗀 것으로 처리
        if (!Input.GetMouseButton(0))
        {
            ReleasePedals();
            return;
        }

        if (!Input.GetMouseButtonDown(0)) return;   // 누른 채 커서가 페달 밖으로 나가도 계속 밟음

        // UI 버튼을 누를 때 뒤쪽 페달까지 눌리는 것을 막음
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = viewCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, clickDistance)) return;

        pressedPedal = PedalOf(hit.collider);
        if (pressedPedal != null) pressedPedal.Held = true;
    }

    private Pedal3D19 PedalOf(Collider hitCollider)
    {
        if (accelerator != null && hitCollider == accelerator.ClickCollider) return accelerator;
        if (brake != null && hitCollider == brake.ClickCollider) return brake;
        return null;
    }

    private void ReleasePedals()
    {
        pressedPedal = null;
        if (accelerator != null) accelerator.Held = false;
        if (brake != null) brake.Held = false;

        // 다음 Update를 기다리지 않고 바로 알림. 꺼지는 중이라 Update가 다시 안 올 수 있음
        if (puzzle.TryGet(out var p))
        {
            p.SetAccelerator(false);
            p.SetBrake(false);
        }
    }

    #endregion


    private void OnSolved()
    {
        cleared = true;
        ReleasePedals();

        if (PuzzleManager.Instance != null)
            PuzzleManager.Instance.ReportSolved(Puzzle19.Id3D, PuzzleDimension.ThreeD);

        Debug.Log($"[{nameof(CarPedals3D19)}] 3단계 통과. 3D-19 클리어");
    }
}
