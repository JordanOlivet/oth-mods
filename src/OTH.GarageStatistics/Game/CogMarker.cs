using System.Collections.Generic;
using BepInEx.Logging;
using OTH.GarageStatistics.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VehiclePhysics;

namespace OTH.GarageStatistics.Game;

/// <summary>The live car the card shows, and its CoG height as read before any parts correction (spec 6.7 step 5).</summary>
internal sealed record MarkerTarget(VPVehicleController Vehicle, double LiveCogHeightM);

/// <summary>
/// The center-of-gravity marker over the live car (spec 4.12, F9): an overlay canvas of its own, above everything, so it
/// shows through the bodywork. Placed each frame from the car's rigidbody; the ground under it is measured at most
/// every 0.5 s. A failure switches it off until the menu reopens.
/// The garage shows a copy of the car, on a layer of its own, far from the live car (seen 2026-12-20): while the menu
/// has one, the live car's CoG and ground are drawn at the same place in the copy's frame, or the marker would never
/// be on the screen (journal 2026-12-19-r7-othcarstats, E.10).
/// </summary>
internal sealed class CogMarker(ManualLogSource log, WarnOnce warnings)
{
    public const string RootName = "OTH.GarageStatistics.CogMarker";

    private const int SortingOrder = 32000;
    private const double CameraSearchSeconds = 1;
    private const double GroundMeasureSeconds = 0.5;

    private readonly List<(RectTransform Outline, RectTransform Dash)> dashes = [];
    private GameObject? root;
    private RectTransform? icon;
    private RectTransform? tag;
    private TextMeshProUGUI? tagText;
    private Camera? camera;
    private int cameraLayer;
    private double nextCameraSearch;
    private double? groundY;
    private double nextGroundMeasure;
    private string measuredText = "";
    private double measuredUnit;
    private double tagTextWidth;
    private bool failed;
    private bool shownThisVisit;
    private bool hiddenLogged;

    /// <summary>Draws the marker over <paramref name="target"/>, or over the garage's <paramref name="copy"/> of it, for this frame.</summary>
    public void Tick(double nowSeconds, MarkerTarget target, GameObject? copy, SchematicModel schematic, CardTexts texts, CardView card)
    {
        if (failed)
        {
            return;
        }

        try
        {
            if (!Draw(nowSeconds, target, copy, schematic, texts, card))
            {
                Hide();
            }
        }
        catch (System.Exception exception)
        {
            failed = true;
            Destroy();
            log.LogWarning($"The center-of-gravity marker failed ({exception.GetType().Name}: {exception.Message}); it stays off until the menu is reopened\n{exception.StackTrace}");
        }
    }

    public void Hide()
    {
        if (root != null && root.activeSelf)
        {
            root.SetActive(false);
        }
    }

    /// <summary>The menu closed: the marker goes, and a failed one may show again at the next visit.</summary>
    public void Close()
    {
        Destroy();
        failed = shownThisVisit = hiddenLogged = false;
        camera = null;
        groundY = null;
        nextCameraSearch = nextGroundMeasure = 0;
    }

    private bool Draw(double nowSeconds, MarkerTarget target, GameObject? copy, SchematicModel schematic, CardTexts texts, CardView card)
    {
        VPVehicleController vehicle = target.Vehicle;
        if (vehicle == null)
        {
            return false;
        }

        bool onCopy = copy != null && copy.activeInHierarchy;
        Transform car = onCopy ? copy!.transform : vehicle.transform;
        Rigidbody? body = vehicle.cachedRigidbody ?? vehicle.GetComponent<Rigidbody>();
        if (body == null || CameraFor(car.gameObject.layer, nowSeconds) is not { } view)
        {
            return false;
        }

        Vector3 cogLocal = vehicle.transform.InverseTransformPoint(body.worldCenterOfMass);
        Vector3 cog = car.TransformPoint(cogLocal);
        if (nowSeconds >= nextGroundMeasure)
        {
            nextGroundMeasure = nowSeconds + GroundMeasureSeconds;
            groundY = LiveCarReader.ContactGroundY(vehicle);
        }

        double ground = CogMarkerLayout.GroundY(groundY, cogLocal.y, target.LiveCogHeightM, schematic.CogHeightM);
        Vector3 groundPoint = car.TransformPoint(new Vector3(cogLocal.x, (float)ground, cogLocal.z));
        double shift = schematic.PreviewCogHeightM is { } preview ? preview - schematic.CogHeightM : 0;
        Vector3 shown = cog + car.up * (float)shift;

        Ensure(card);
        double unit = CogMarkerLayout.Unit(Screen.height);
        string text = card.Glyphs.Apply(CogMarkerLayout.TagText(texts, schematic.HeightText, schematic.PreviewHeightText));
        if (text != measuredText || unit != measuredUnit)
        {
            tagText!.fontSize = (float)(CogMarkerLayout.TagTextSize * unit);
            tagText.text = text;
            tagTextWidth = tagText.GetPreferredValues(text).x;
            measuredText = text;
            measuredUnit = unit;
        }

        ScreenPoint cogOnScreen = Project(view, shown);
        MarkerPlacement? placement = CogMarkerLayout.Place(
            Screen.width, Screen.height, cogOnScreen, Project(view, groundPoint), tagTextWidth, card.ScreenRect());
        if (placement is null)
        {
            if (!hiddenLogged)
            {
                hiddenLogged = true;
                log.LogInfo($"CoG marker hidden: the CoG projects to ({cogOnScreen.X:0}, {cogOnScreen.Y:0}) at depth {cogOnScreen.Depth:0.##} "
                    + $"on a {Screen.width}x{Screen.height} screen through camera '{view.name}'");
            }

            return false;
        }

        Apply(placement);
        root!.SetActive(true);
        if (!shownThisVisit)
        {
            shownThisVisit = true;
            log.LogInfo($"CoG marker shows over {(onCopy ? "the garage's copy " : "the live car ")}'{car.name}' through camera '{view.name}': tag on the {placement.Side.ToString().ToLowerInvariant()}, "
                + $"{placement.Dashes.Count} dash(es) to the ground {(groundY is null ? "from the CoG height" : "from the wheels")}, '{text}'");
        }

        return true;
    }

    private static ScreenPoint Project(Camera view, Vector3 world)
    {
        Vector3 point = view.WorldToScreenPoint(world);
        return new ScreenPoint(point.x, point.y, point.z);
    }

    private void Apply(MarkerPlacement placement)
    {
        double unit = placement.Unit;
        Place(icon!, placement.Icon);
        Place(tag!, placement.Tag);
        for (int index = 0; index < placement.Dashes.Count; index++)
        {
            if (index == dashes.Count)
            {
                dashes.Add((Box($"Line.Dash.{index}.Outline", CogMarkerLayout.OutlineColor), Box($"Line.Dash.{index}", CogMarkerLayout.DashColor)));
            }

            MarkerDash dash = placement.Dashes[index];
            double outline = 2 * CogMarkerLayout.OutlineWidth * unit;
            Place(dashes[index].Outline, dash, dash.Length + outline, CogMarkerLayout.DashThickness * unit + outline);
            Place(dashes[index].Dash, dash, dash.Length, CogMarkerLayout.DashThickness * unit);
        }

        for (int index = 0; index < dashes.Count; index++)
        {
            bool used = index < placement.Dashes.Count;
            dashes[index].Outline.gameObject.SetActive(used);
            dashes[index].Dash.gameObject.SetActive(used);
        }
    }

    private static void Place(RectTransform rect, ScreenRect place)
    {
        rect.anchoredPosition = new Vector2((float)place.X, (float)place.Y);
        rect.sizeDelta = new Vector2((float)place.Width, (float)place.Height);
    }

    private static void Place(RectTransform rect, MarkerDash dash, double length, double thickness)
    {
        rect.anchoredPosition = new Vector2((float)dash.CenterX, (float)dash.CenterY);
        rect.sizeDelta = new Vector2((float)length, (float)thickness);
        rect.localEulerAngles = new Vector3(0, 0, (float)dash.AngleDegrees);
    }

    // The objects are made at the first frame that draws, and again when a scene change took them away.
    private void Ensure(CardView card)
    {
        if (root != null)
        {
            return;
        }

        dashes.Clear();
        measuredText = "";
        DrawnSpriteTextures.Ensure(log);
        root = new GameObject(RootName);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        CanvasGroup group = root.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        // The dashes are made under the icon as they are needed, so they draw first.
        Image picture = Child("Icon", root.transform, new Vector2(0, 0)).gameObject.AddComponent<Image>();
        picture.sprite = DrawnSpriteTextures.Get(DrawnSprite.Cog);
        picture.raycastTarget = false;
        icon = picture.rectTransform;

        tag = Child("Tag", root.transform, new Vector2(0, 0));
        Image panel = tag.gameObject.AddComponent<Image>();
        panel.color = ToColor(CogMarkerLayout.TagPanel);
        panel.raycastTarget = false;
        RectTransform textRect = Child("Tag.Text", tag, new Vector2(0.5f, 0.5f));
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        tagText = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        GameTextStyle body = card.Body;
        tagText.font = body.Font;
        tagText.fontSharedMaterial = body.Material;
        tagText.fontStyle = body.FontStyle;
        tagText.color = ToColor(CogMarkerLayout.TagTextColor);
        tagText.richText = true;
        tagText.alignment = TextAlignmentOptions.Center;
        tagText.textWrappingMode = TextWrappingModes.NoWrap;
        tagText.raycastTarget = false;
        root.SetActive(false);
    }

    private RectTransform Box(string name, Rgba color)
    {
        RectTransform rect = Child(name, root!.transform, new Vector2(0.5f, 0.5f));
        rect.SetSiblingIndex(icon!.GetSiblingIndex());
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = ToColor(color);
        image.raycastTarget = false;
        return rect;
    }

    private static RectTransform Child(string name, Transform parent, Vector2 pivot)
    {
        var target = new GameObject(name);
        RectTransform rect = target.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = pivot;
        return rect;
    }

    private Camera? CameraFor(int layer, double nowSeconds)
    {
        // The marker moves between the garage's copy and the live car, on two layers no one camera may see.
        if (camera != null && Usable(camera) && layer == cameraLayer)
        {
            return camera;
        }

        // A new layer is searched at once: the throttle is for a search that found nothing, not for a switch.
        bool layerChanged = layer != cameraLayer;
        camera = null;
        if (!layerChanged && nowSeconds < nextCameraSearch)
        {
            return null;
        }

        cameraLayer = layer;
        nextCameraSearch = nowSeconds + CameraSearchSeconds;
        Camera? main = Camera.main;
        var cameras = new List<Camera>();
        if (main != null)
        {
            cameras.Add(main);
        }

        foreach (Camera other in Camera.allCameras)
        {
            if (other != null && (main == null || other.Pointer != main.Pointer))
            {
                cameras.Add(other);
            }
        }

        var candidates = cameras.ConvertAll(candidate => new CameraCandidate(
            main != null && candidate.Pointer == main.Pointer, Usable(candidate), (candidate.cullingMask & (1 << layer)) != 0, candidate.depth));
        if (CameraChoice.Pick(candidates) is { } picked)
        {
            camera = cameras[picked];
            log.LogInfo($"CoG marker camera: '{camera.name}' for the car's layer {layer}, among "
                + string.Join(", ", cameras.ConvertAll(candidate => Describe(candidate, layer))));
            return camera;
        }

        warnings.Warn("The center-of-gravity marker found no camera that draws the car; it stays hidden (it looks again every second)");
        return null;
    }

    private static string Describe(Camera candidate, int layer) =>
        $"'{candidate.name}' (depth {candidate.depth}, {(Usable(candidate) ? "usable" : "unusable")}, "
        + $"{((candidate.cullingMask & (1 << layer)) != 0 ? "sees" : "does not see")} the layer, mask {candidate.cullingMask:X})";

    private static bool Usable(Camera candidate) =>
        candidate.isActiveAndEnabled && candidate.targetTexture == null && candidate.cameraType == CameraType.Game;

    private void Destroy()
    {
        if (root != null)
        {
            Object.Destroy(root);
        }

        root = null;
        icon = tag = null;
        tagText = null;
        dashes.Clear();
    }

    private static Color ToColor(Rgba color) => new((float)color.R, (float)color.G, (float)color.B, (float)color.A);
}
