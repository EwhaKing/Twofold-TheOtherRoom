using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class stick3d18 : MonoBehaviour, IInteractable
{
    private int stageNumber;
    private int stickNumber;

    private gamemanager3D18 manager;

    public int StageNumber => stageNumber;
    public int StickNumber => stickNumber;

    // Puzzle18 연동용 인덱스 (0~19)
    public int StickIndex =>
        (stageNumber - 1) * 4 + (stickNumber - 1);

    private bool isActive = false;

    public bool CanInteract =>
        isActive &&
        manager != null &&
        manager.CanPressStick(this);

    [Header("Light")]
    [SerializeField] private Light pointLight;

    [Header("Colors")]
    [SerializeField] private Color inactiveColor = Color.gray;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color correctColor =
        new Color32(0, 254, 4, 255);
    [SerializeField] private Color wrongColor =
        new Color32(255, 0, 30, 255);

    private Renderer lightRenderer;
    private Material mat;

    private int interactableLayer;
    private int ignoreRaycastLayer;

    public void Setup(
        gamemanager3D18 puzzleManager,
        int stage,
        int stick)
    {
        manager = puzzleManager;
        stageNumber = stage;
        stickNumber = stick;
    }

    private void Awake()
    {
        interactableLayer = LayerMask.NameToLayer("Interactable");
        ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");


        lightRenderer = GetComponent<Renderer>();

        if (lightRenderer != null)
        {
            mat = lightRenderer.material;
            mat.EnableKeyword("_EMISSION");
        }

        TurnOff();
    }

    public void Interact()
    {
        if (!CanInteract)
            return;

        manager.TryPressStick(this);
    }

    public void SetActiveLight()
    {
        SetInteraction(true);
        SetLight(activeColor);
    }

    public void SetCorrectLight()
    {
        SetInteraction(false);
        SetLight(correctColor);
    }

    public void SetWrongLight()
    {
        SetInteraction(false);
        SetLight(wrongColor);
    }

    private void SetInteraction(bool active)
    {
        isActive = active && interactableLayer != -1;

        gameObject.layer = isActive
            ? interactableLayer
            : ignoreRaycastLayer;
    }

    private void SetLight(Color color)
    {
        if (pointLight != null)
        {
            pointLight.enabled = true;
            pointLight.color = color;
        }

        if (mat != null)
        {
            mat.color = color;

            mat.SetColor(
                "_EmissionColor", color * 3f
            );
        }
    }

    public void TurnOff()
    {
        SetInteraction(false);

        if (pointLight != null)
            pointLight.enabled = false;

        if (mat != null)
        {
            mat.color = inactiveColor;
            mat.SetColor("_EmissionColor", Color.black);
        }
    }

    private void OnDestroy()
    {
        if (mat != null)
            Destroy(mat);
    }
}