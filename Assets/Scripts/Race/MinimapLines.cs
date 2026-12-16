using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class MinimapLines : MaskableGraphic
{
    [SerializeField] private float thickness = 5f;
    [SerializeField] private float outline = 3f;
    [SerializeField] private Color outlineColor = new Color(0.02f, 0.2f, 0.26f);

    private readonly List<Vector2[]> routes = new List<Vector2[]>();

    protected override void Awake()
    {
        if (TryGetComponent(out CanvasRenderer _) == false)
        {
            gameObject.AddComponent<CanvasRenderer>();
        }

        base.Awake();
    }

    public void Show(List<Vector2[]> value)
    {
        routes.Clear();
        routes.AddRange(value);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        AddRoutes(helper, thickness + outline * 2f, outlineColor);
        AddRoutes(helper, thickness, color);
    }

    private void AddRoutes(VertexHelper helper, float width, Color32 tint)
    {
        foreach (Vector2[] route in routes)
        {
            for (int i = 1; i < route.Length; i++)
            {
                AddSegment(helper, route[i - 1], route[i], width, tint);
            }
        }
    }

    private static void AddSegment(VertexHelper helper, Vector2 from, Vector2 to, float width, Color32 tint)
    {
        Vector2 along = (to - from).normalized * (width * 0.5f);
        Vector2 side = new Vector2(-along.y, along.x);
        int start = helper.currentVertCount;

        helper.AddVert(from - along - side, tint, Vector2.zero);
        helper.AddVert(from - along + side, tint, Vector2.zero);
        helper.AddVert(to + along + side, tint, Vector2.zero);
        helper.AddVert(to + along - side, tint, Vector2.zero);

        helper.AddTriangle(start, start + 1, start + 2);
        helper.AddTriangle(start + 2, start + 3, start);
    }
}
