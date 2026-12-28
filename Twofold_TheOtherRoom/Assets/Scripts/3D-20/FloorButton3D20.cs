using System;
using UnityEngine;

// 컨트롤러가 이벤트 받았을 때 색 구분할 수 있게 해야 함, spotlight material도 잡아서 바꿔야함.
public enum FloorButtonState { Off, On }
public enum LightColor {Red, Yellow, Green, Blue}
public class FloorButton3D20 : MonoBehaviour
{
    [Header("Color")]
    [SerializeField] private LightColor color;

    [Header("Linked Spotlight")]
    [SerializeField] private Renderer lightRenderer;

    [Header("Floor Button & Spotlight Materials")]
    [SerializeField] private Material offMat;
    [SerializeField] private Material onMat;

    public LightColor Color => color;
    private Renderer btnRenderer;
    private bool isPlayerOn = false;
    private FloorButtonState currentState = FloorButtonState.Off;

    public event Action<FloorButton3D20> OnToggled;

    void Awake()
    {
        btnRenderer = GetComponent<Renderer>();
    }

    void OnTriggerEnter(Collider other)
    {   
        if(!other.CompareTag("Player") || isPlayerOn) return;

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(SFXType.SteppingNormal);
        }
        isPlayerOn = true;
        OnToggled?.Invoke(this);
    }

    void OnTriggerExit(Collider other)
    {
        if(!other.CompareTag("Player")) return;
        isPlayerOn = false;
    }

    #region 컨트롤러 호출 API
    public void SetOff()
    {
        currentState = FloorButtonState.Off;
        ChangeMaterial();
    }

    public void SetOn()
    {
        currentState = FloorButtonState.On;
        ChangeMaterial();
    }
    #endregion

    void ChangeMaterial()
    {
        if(currentState == FloorButtonState.Off)
        {
            btnRenderer.sharedMaterial = offMat;
            lightRenderer.sharedMaterial = offMat;
        }
        else
        {
            btnRenderer.sharedMaterial = onMat;
            lightRenderer.sharedMaterial = onMat;
        }
    }

}
