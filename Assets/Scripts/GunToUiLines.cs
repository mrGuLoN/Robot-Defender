using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ShopView : MonoBehaviour
{
    [SerializeField] private ShopController _shop;

    private class LineEntry
    {
        public GameObject    Go;
        public RectTransform Rect;
        public Image         Image;
        public Transform     WorldPoint;
        public RectTransform Panel;
    }

    private readonly List<LineEntry> _lines = new List<LineEntry>();
    private bool _built;
    private static Sprite _defaultSprite;

    public void Redraw()
    {
        if (_shop == null || _shop.Canvas == null || _shop.Gun == null) return;

        if (!_built) Build();
        if (_shop.WorldCamera == null) return;

        for (int i = 0; i < _lines.Count; i++)
            UpdateLine(_lines[i]);
    }

    public void DestroyAllLines()
    {
        Clear();

        if (_shop == null || _shop.Canvas == null) return;

        var toDestroy = new List<GameObject>();
        foreach (Transform child in _shop.Canvas.transform)
            if (child.name.StartsWith("Line_"))
                toDestroy.Add(child.gameObject);

        foreach (var go in toDestroy)
        {
            if (Application.isPlaying) Destroy(go);
            else                       DestroyImmediate(go);
        }
    }

    private void Clear()
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            var l = _lines[i];
            if (l?.Go == null) continue;

            if (Application.isPlaying) Destroy(l.Go);
            else                       DestroyImmediate(l.Go);
        }

        _lines.Clear();
        _built = false;
    }

    private void Build()
    {
        if (_built) return;
        if (_shop == null || _shop.Gun == null) return;

        CreateLine(_shop.Gun.damagePoint,   _shop.DamagePanel);
        CreateLine(_shop.Gun.sprayPoint,    _shop.SprayPanel);
        CreateLine(_shop.Gun.fireRatePoint, _shop.FireRatePanel);

        _built = true;
    }

    private void CreateLine(Transform worldPoint, RectTransform panel)
    {
        if (worldPoint == null || panel == null) return;

        var go = new GameObject($"Line_{worldPoint.name}", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(_shop.Canvas.transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin  = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot      = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;

        var img = go.GetComponent<Image>();
        img.color         = _shop.LineColor;
        img.sprite        = _shop.LineSprite != null ? _shop.LineSprite : GetDefaultSprite();
        img.raycastTarget = false;
        img.type          = Image.Type.Simple;

        if (_shop.SendToBack) go.transform.SetAsFirstSibling();

        _lines.Add(new LineEntry
        {
            Go = go, Rect = rt, Image = img,
            WorldPoint = worldPoint, Panel = panel
        });
    }

    private void UpdateLine(LineEntry l)
    {
        if (l.WorldPoint == null || l.Panel == null) { l.Image.enabled = false; return; }

        Vector2 a = World3DToCanvasLocal(l.WorldPoint.position);
        Vector2 b = UIPosToCanvasLocal(l.Panel);

        Vector2 dir  = b - a;
        float   dist = dir.magnitude;

        if (dist < 0.5f) { l.Image.enabled = false; return; }

        l.Image.enabled      = true;
        l.Rect.localPosition = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
        l.Rect.sizeDelta     = new Vector2(dist, _shop.LineThickness);
        l.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    private Vector2 World3DToCanvasLocal(Vector3 worldPos)
    {
        var canvasRect = (RectTransform)_shop.Canvas.transform;

        switch (_shop.Canvas.renderMode)
        {
            case RenderMode.ScreenSpaceOverlay:
            {
                Vector2 screen = _shop.WorldCamera.WorldToScreenPoint(worldPos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screen, null, out var local);
                return local;
            }
            case RenderMode.ScreenSpaceCamera:
            {
                Vector2 screen = _shop.WorldCamera.WorldToScreenPoint(worldPos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screen, _shop.Canvas.worldCamera, out var local);
                return local;
            }
            default:
            {
                var plane = new Plane(canvasRect.forward, canvasRect.position);
                Vector2 screen = _shop.WorldCamera.WorldToScreenPoint(worldPos);
                var ray = _shop.WorldCamera.ScreenPointToRay(screen);
                if (plane.Raycast(ray, out float enter))
                    return canvasRect.InverseTransformPoint(ray.GetPoint(enter));
                return Vector2.zero;
            }
        }
    }

    private Vector2 UIPosToCanvasLocal(RectTransform ui)
    {
        var canvasRect = (RectTransform)_shop.Canvas.transform;
        return canvasRect.InverseTransformPoint(ui.position);
    }

    private static Sprite GetDefaultSprite()
    {
        if (_defaultSprite != null) return _defaultSprite;

        const int size = 4;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, Color.white);
        tex.Apply();

        _defaultSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _defaultSprite;
    }
}