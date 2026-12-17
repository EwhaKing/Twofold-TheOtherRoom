using System.Collections;
using UnityEngine;

public class NetPuzzleGameManager : MonoBehaviour
{
    [Header("퍼즐 설정")]
    [Tooltip("팀원과 약속한 이 퍼즐의 고유 ID (예: 2D-1, 2D-3 등)")]
    public string puzzleID = "2D-3"; 
    public PuzzleDimension dimension = PuzzleDimension.TwoD;

    [Header("검사할 전개도 슬롯들 (5개)")]
    public NetPuzzleSlot[] puzzleSlots;

    [Header("퍼즐 판 전체 (Puzzle_Net)")]
    public GameObject puzzleContainer;

    [Header("깨지는 연출 스크립트 연결")]
    public PuzzleBreakEffect breakEffect; // 깨지는 연출 그룹 스크립트

    // [Header("줌 컨트롤러 연결")]
    // public NetPuzzleZoomController zoomController; // 줌 컨트롤러 추가

    // private void Start()
    // {
    //     // 씬/Canvas 구조를 수정하지 않고, 2D-3_panel 스스로 어두운 필터보다 맨 위로 나오도록 설정
    //     Canvas parentCanvas = GetComponentInParent<Canvas>();
    //     if (parentCanvas != null)
    //     {
    //         parentCanvas.overrideSorting = true;
    //         parentCanvas.sortingOrder = 100;
    //     }
    // }

    private const float ResetDelay = 0.3f;
    private const float BreakDelay = 0.5f;

    // 대기 중 코루틴
    private bool isChecking;
    private bool isResetting;
    private bool isBreaking;

    private void OnEnable()
    {
        // 닫힘으로 끊긴 판정, 리셋, 연출 재개
        if (isChecking) StartCoroutine(DelayedCheck());
        if (isResetting) StartCoroutine(ResetPuzzleWithDelay());
        if (isBreaking) StartCoroutine(PlayBreakEffectAfterDelay());
    }

    public void CheckPuzzleComplete()
    {
        StartCoroutine(DelayedCheck());
    }

    private IEnumerator DelayedCheck()
    {
        isChecking = true;
        yield return null;
        isChecking = false;

        CheckSlots();
    }

    private void CheckSlots()
    {
        if (puzzleSlots == null || puzzleSlots.Length == 0) return;

        int filledCount = 0;
        bool hasWrongItem = false;

        foreach (NetPuzzleSlot slot in puzzleSlots)
        {
            NetPuzzleDragItem itemInSlot = slot.GetComponentInChildren<NetPuzzleDragItem>();

            if (itemInSlot != null)
            {
                filledCount++;
                if (itemInSlot.itemID != slot.correctItemID)
                {
                    hasWrongItem = true;
                }
            }
        }

        if (filledCount == puzzleSlots.Length)
        {
            if (!hasWrongItem)
            {
                Debug.Log("🎉 축하합니다! 퍼즐 성공!");
                OnPuzzleSuccess();
            }
            else
            {
                Debug.Log("❌ 틀린 위치가 있습니다! 0.3초 뒤 원위치로 리셋됩니다.");

                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlaySFX(SFXType.WrongBtn);

                StartCoroutine(ResetPuzzleWithDelay());
            }
        }
    }

    private IEnumerator ResetPuzzleWithDelay()
    {
        isResetting = true;
        yield return new WaitForSeconds(ResetDelay);
        isResetting = false;

        foreach (NetPuzzleSlot slot in puzzleSlots)
        {
            NetPuzzleDragItem item = slot.GetComponentInChildren<NetPuzzleDragItem>();
            if (item != null)
            {
                item.ResetToOriginalPosition();
                slot.isCorrect = false;
            }
        }
    }

    private void OnPuzzleSuccess()
    {
        // 1. PuzzleManager에 퍼즐 해결 보고 
        if (PuzzleManager.Instance != null)
        {
            PuzzleManager.Instance.ReportSolved(puzzleID, dimension);
        }
        else
        {
            Debug.LogWarning("PuzzleManager가 씬에 배치되지 않았습니다!");
        }

        // 2. 기존 퍼즐 슬롯(조각들) 비활성화
        if (puzzleSlots != null)
        {
            foreach (NetPuzzleSlot slot in puzzleSlots)
            {
                if (slot == null) continue;
                // 드래그 비활성화
                NetPuzzleDragItem dragItem = slot.GetComponentInChildren<NetPuzzleDragItem>();
                if (dragItem != null)
                    dragItem.enabled = false;
            }
        }

        // // 3. 줌 컨트롤러에 확대 상태 전달
        // if (zoomController != null)
        // {
        //     zoomController.ZoomInToPuzzle();
        // }

        // 4. 깨지는 연출 오브젝트 활성화 및 시작
        StartCoroutine(PlayBreakEffectAfterDelay());
    }

    private IEnumerator PlayBreakEffectAfterDelay()
    {
        isBreaking = true;
        yield return new WaitForSeconds(BreakDelay);
        isBreaking = false;

        if (breakEffect != null)
        {
            breakEffect.gameObject.SetActive(true);
            breakEffect.PrepareEffect();
        }
    }
}



