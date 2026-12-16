using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Minimap : MonoBehaviour
{
    [SerializeField] private CanvasGroup content;
    [SerializeField] private MinimapLines lines;
    [SerializeField] private Sprite dotSprite;
    [SerializeField] private float dotSize = 18f;
    [SerializeField] private float localDotSize = 26f;

    private readonly List<Image> dots = new List<Image>();
    private Vector2 worldCenter;
    private float scale;
    private bool ready;

    private void Start()
    {
        TrackPath path = TrackPath.Current;

        if (path == null || path.routes.Count == 0)
        {
            content.alpha = 0f;
            return;
        }

        FitTrack(path);
        DrawTrack(path);
        ready = true;
    }

    private void Update()
    {
        RaceManager raceManager = RaceManager.Instance;

        if (ready == false || raceManager == null)
        {
            return;
        }

        List<BikeController> bikes = raceManager.GetStandings();

        while (dots.Count < bikes.Count)
        {
            dots.Add(CreateDot());
        }

        for (int i = 0; i < dots.Count; i++)
        {
            bool used = i < bikes.Count;
            dots[i].enabled = used;

            if (used)
            {
                ShowDot(dots[i], bikes[i]);
            }
        }
    }

    private void ShowDot(Image dot, BikeController bike)
    {
        bool local = bike == BikeController.Local;

        dot.color = bike.BikeColor;
        dot.rectTransform.sizeDelta = Vector2.one * (local ? localDotSize : dotSize);
        dot.rectTransform.localPosition = ToMap(bike.transform.position);

        if (local)
        {
            dot.transform.SetAsLastSibling();
        }
    }

    private void FitTrack(TrackPath path)
    {
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);

        foreach (TrackRoute route in path.routes)
        {
            foreach (Vector3 point in route.points)
            {
                min = Vector2.Min(min, new Vector2(point.x, point.z));
                max = Vector2.Max(max, new Vector2(point.x, point.z));
            }
        }

        Rect area = lines.rectTransform.rect;
        Vector2 size = Vector2.Max(max - min, Vector2.one);

        worldCenter = (min + max) * 0.5f;
        scale = Mathf.Min(area.width / size.x, area.height / size.y);
    }

    private void DrawTrack(TrackPath path)
    {
        List<Vector2[]> mapped = new List<Vector2[]>();

        foreach (TrackRoute route in path.routes)
        {
            Vector2[] points = new Vector2[route.points.Count];

            for (int i = 0; i < points.Length; i++)
            {
                points[i] = ToMap(route.points[i]);
            }

            mapped.Add(points);
        }

        lines.Show(mapped);
    }

    private Vector2 ToMap(Vector3 world)
    {
        return (new Vector2(world.x, world.z) - worldCenter) * scale;
    }

    private Image CreateDot()
    {
        GameObject dot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
        dot.transform.SetParent(lines.transform, false);

        Image image = dot.GetComponent<Image>();
        image.sprite = dotSprite;
        image.raycastTarget = false;
        return image;
    }
}
