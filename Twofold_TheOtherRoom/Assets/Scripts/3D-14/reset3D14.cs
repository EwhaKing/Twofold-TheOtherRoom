using UnityEngine;

public class reset3D14 : MonoBehaviour
{
    private board3D14 board;

    [Header("Inspection Camera")]
    [SerializeField] private Camera inspectionCamera;

    // 리셋 허용 InspectionCameraRig 카메라 인덱스
    [SerializeField] private int resetCameraIndex = 0;

    [Header("Figures")]
    [SerializeField] private figure3D14[] figures;

    private void Awake()
    {
        board = GetComponentInParent<board3D14>();
    }

    private void Update()
    {
        if (board != null && board.IsSolved)
            return;

        if (!IsInspectionView())
            return;

        if (Input.GetMouseButtonDown(0))
        {
            TryReset();
        }
    }

    private bool IsInspectionView()
    {
        InspectionCameraRig rig = InspectionCameraRig.Instance;

        if (rig == null || !rig.IsViewing || rig.IsMoving)
            return false;

        return rig.currentCameraIndex == resetCameraIndex;
    }

    private void TryReset()
    {
        Camera inspectionCamera =
            InspectionCameraRig.Instance.ViewCamera;

        if (inspectionCamera == null)
            return;

        Ray ray = inspectionCamera.ScreenPointToRay(
            Input.mousePosition
        );

        if (!RaycastIgnoringBoard(ray, out RaycastHit hit))
        {
            return;
        }

        if (hit.transform != transform &&
            !hit.transform.IsChildOf(transform))
        {
            return;
        }

        ResetPuzzle();
    }

    // 보드 상호작용 콜라이더 제외 가장 가까운 충돌
    private bool RaycastIgnoringBoard(Ray ray, out RaycastHit nearest)
    {
        nearest = default;
        bool found = false;

        foreach (RaycastHit hit in Physics.RaycastAll(ray))
        {
            if (board != null && hit.collider.gameObject == board.gameObject) continue;
            if (found && hit.distance >= nearest.distance) continue;

            nearest = hit;
            found = true;
        }

        return found;
    }

    public void ResetPuzzle()
    {
        if (figures == null)
            return;

        foreach (figure3D14 figure in figures)
        {
            if (figure == null)
                continue;

            figure.ResetPos();
        }
    }
}