using System.Collections.Generic;
using UnityEngine;

public class PictureLightController3D20 : MonoBehaviour
{
    private const int R = 1 << (int)LightColor.Red;
    private const int Y = 1 << (int)LightColor.Yellow;
    private const int G = 1 << (int)LightColor.Green;
    private const int B = 1 << (int)LightColor.Blue;

    [Header("Buttons")]
    [SerializeField] private FloorButton3D20[] buttons;

    [Header("Light")]
    [SerializeField] private Light pictureLight;

    [Header("Single Colors")]
    [SerializeField] private Color red = new(1f, 0f, 0f);
    [SerializeField] private Color yellow = new(1f, 1f, 0f);
    [SerializeField] private Color green = new(0f, 1f, 0f);
    [SerializeField] private Color blue = new(0f, 0f, 1f);

    [Header("Mixed Colors")]
    [Tooltip("빨강 + 노랑")]
    [SerializeField] private Color orange = new(1f, 0.5f, 0f);
    [Tooltip("빨강 + 파랑")]
    [SerializeField] private Color purple = new(0.5f, 0f, 1f);
    [Tooltip("노랑 + 초록")]
    [SerializeField] private Color lime = new(0.5f, 1f, 0f);
    [Tooltip("노랑 + 파랑")]
    [SerializeField] private Color white = new(1f, 1f, 1f);
    [Tooltip("초록 + 파랑")]
    [SerializeField] private Color cyan = new(0f, 1f, 1f);

    [Header("Pictures")]
    [Tooltip("주황 조명에서 꺼짐")]
    [SerializeField] private GameObject cloud;
    [Tooltip("노랑 조명에서 꺼짐")]
    [SerializeField] private GameObject house;
    [Tooltip("보라 조명에서 꺼짐")]
    [SerializeField] private GameObject grass;
    [Tooltip("파랑 조명에서 꺼짐")]
    [SerializeField] private GameObject sun;

    [Header("Canvas")]
    [Tooltip("canvas 배경의 Mesh Renderer")]
    [SerializeField] private Renderer canvas;

    [Header("Off Colors")]
    [Tooltip("불 다 껐을 때 그림 색")]
    [SerializeField] private Color pictureOffColor = Color.white;
    [Tooltip("불 다 껐을 때 캔버스 색")]
    [SerializeField] private Color canvasOffColor = Color.white;

    private readonly List<FloorButton3D20> onButtons = new();

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private MaterialPropertyBlock block;
    private Renderer cloudRenderer, houseRenderer, grassRenderer, sunRenderer;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        cloudRenderer = cloud.GetComponent<Renderer>();
        houseRenderer = house.GetComponent<Renderer>();
        grassRenderer = grass.GetComponent<Renderer>();
        sunRenderer = sun.GetComponent<Renderer>();
    }

    void OnEnable()
    {
        foreach (var button in buttons) button.OnToggled += HandlePressed;
    }

    void OnDisable()
    {
        foreach (var button in buttons) button.OnToggled -= HandlePressed;
    }

    void Start()
    {
        foreach (var button in buttons) button.SetOff();
        Initialize();
    }

    void HandlePressed(FloorButton3D20 button)
    {
        if (onButtons.Contains(button))
        {
            button.SetOff();
            onButtons.Remove(button);
        }
        else
        {
            if (onButtons.Count == 2)
            {
                onButtons[0].SetOff();
                onButtons.RemoveAt(0);
            }
            button.SetOn();
            onButtons.Add(button);
        }
        Initialize();
    }

    void Initialize()
    {
        int mask = GetColorMask();
        ChangeLightColor(mask);
        ChangeDrawing(mask);
        ChangeBaseColors(mask != 0);
    }

    int GetColorMask()
    {
        int mask = 0;
        foreach (var button in onButtons) mask |= 1 << (int)button.Color;
        return mask;
    }

    void ChangeLightColor(int mask)
    {
        pictureLight.enabled = mask != 0;
        if (mask == 0) return;

        pictureLight.color = mask switch
        {
            R => red,
            Y or (R | G) => yellow,
            G => green,
            B => blue,
            R | Y => orange,
            R | B => purple,
            Y | G => lime,
            Y | B => white,
            G | B => cyan,
            _ => Color.black
        };
    }

    void ChangeDrawing(int mask)
    {
        cloud.SetActive(mask != (R | Y));
        house.SetActive(mask != Y && mask != (R | G));
        grass.SetActive(mask != (R | B));
        sun.SetActive(mask != B);
    }

    void ChangeBaseColors(bool isLightOn)
    {
        Color light = pictureLight.color;
        SetBaseColor(canvas, isLightOn ? light : canvasOffColor);

        SetBaseColor(cloudRenderer, isLightOn ? Mix(orange, light) : pictureOffColor);
        SetBaseColor(houseRenderer, isLightOn ? Mix(yellow, light) : pictureOffColor);
        SetBaseColor(grassRenderer, isLightOn ? Mix(purple, light) : pictureOffColor);
        SetBaseColor(sunRenderer, isLightOn ? Mix(blue, light) : pictureOffColor);
    }

    Color Mix(Color answer, Color light) =>
        light == white ? white : Color.Lerp(answer, light, 0.5f);

    void SetBaseColor(Renderer target, Color color)
    {
        block.SetColor(BaseColorId, color);
        target.SetPropertyBlock(block);
    }
}
