
using UnityEngine;
using System.Collections;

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

    [Header("Light")]
    [SerializeField] private Light pointLight;

    private Renderer lightRenderer;
    private Material mat;
    private Coroutine blinkCoroutine;

    private bool isLit = false;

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
        if (manager == null)
            return;

        manager.TryPressStick(this);
    }

    public void SetLit(bool lit)
    {
        if (isLit == lit)
            return;

        isLit = lit;

        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        if (lit)
        {
            ColorUtility.TryParseHtmlString(
                "#0EECC0", out Color color
            );

            SetLight(color);
        }
        else
        {
            TurnOff();
        }
    }

    public void BlinkWrong()
    {
        if (isLit)
            return;

        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        blinkCoroutine = StartCoroutine(BlinkRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        ColorUtility.TryParseHtmlString(
            "#FF7B8A", out Color color
        );

        SetLight(color);

        yield return new WaitForSeconds(0.5f);

        blinkCoroutine = null;

        if (!isLit)
            TurnOff();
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
            mat.SetColor(
                "_EmissionColor", color * 3f
            );
        }
    }

    public void TurnOff()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        if (pointLight != null)
            pointLight.enabled = false;

        if (mat != null)
            mat.SetColor("_EmissionColor", Color.black);
    }

    private void OnDestroy()
    {
        if (mat != null)
            Destroy(mat);
    }
}
