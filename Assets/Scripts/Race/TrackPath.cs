using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class TrackRoute
{
    public List<Vector3> points = new List<Vector3>();
}

public class TrackPath : ScriptableObject
{
    private const string ResourceFolder = "TrackPaths/";
    private const float NearDistance = 5f;
    private const float NearMargin = 2.5f;
    private const float WrongDot = -0.35f;
    private const float LookAheadDistance = 6f;

    public List<TrackRoute> routes = new List<TrackRoute>();

    private static TrackPath current;
    private static Scene currentScene;

    public static TrackPath Current
    {
        get
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene != currentScene)
            {
                currentScene = scene;
                current = Resources.Load<TrackPath>(ResourceFolder + scene.name);
            }

            return current;
        }
    }

    public Vector3 ClosestPoint(Vector3 position, out float distance)
    {
        Vector3 closest = position;
        distance = float.MaxValue;

        foreach (TrackRoute route in routes)
        {
            for (int i = 1; i < route.points.Count; i++)
            {
                Vector3 point = ClosestOnSegment(position, route.points[i - 1], route.points[i]);
                float toPoint = Vector3.Distance(position, point);

                if (toPoint < distance)
                {
                    distance = toPoint;
                    closest = point;
                }
            }
        }

        return closest;
    }

    public bool IsWrongWay(Vector3 position, Vector3 moveDirection)
    {
        ClosestPoint(position, out float nearest);

        if (nearest > NearDistance)
        {
            return false;
        }

        foreach (TrackRoute route in routes)
        {
            for (int i = 1; i < route.points.Count; i++)
            {
                Vector3 from = route.points[i - 1];
                Vector3 to = route.points[i];

                if (Vector3.Distance(position, ClosestOnSegment(position, from, to)) > nearest + NearMargin)
                {
                    continue;
                }

                Vector3 along = Flat(to - from);

                if (along != Vector3.zero && Vector3.Dot(along, moveDirection) > WrongDot)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public bool TryGetForward(Vector3 position, out Vector3 forward)
    {
        forward = Vector3.zero;

        TrackRoute bestRoute = null;
        Vector3 start = position;
        int segment = 0;
        float bestScore = float.MaxValue;

        for (int r = 0; r < routes.Count; r++)
        {
            float penalty = r == 0 ? 0f : NearDistance;

            for (int i = 1; i < routes[r].points.Count; i++)
            {
                Vector3 point = ClosestOnSegment(position, routes[r].points[i - 1], routes[r].points[i]);
                float score = Vector3.Distance(position, point) + penalty;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestRoute = routes[r];
                    start = point;
                    segment = i;
                }
            }
        }

        if (bestRoute == null || bestScore > NearDistance * 3f)
        {
            return false;
        }

        forward = Flat(PointAhead(bestRoute.points, start, segment) - start);
        return forward != Vector3.zero;
    }

    private static Vector3 PointAhead(List<Vector3> points, Vector3 start, int segment)
    {
        bool closed = Vector3.Distance(points[0], points[points.Count - 1]) < NearDistance;
        Vector3 target = start;
        float remaining = LookAheadDistance;

        for (int step = 0; step < points.Count; step++)
        {
            float length = Vector3.Distance(target, points[segment]);

            if (length >= remaining)
            {
                return Vector3.MoveTowards(target, points[segment], remaining);
            }

            target = points[segment];
            remaining -= length;
            segment++;

            if (segment >= points.Count)
            {
                if (closed == false)
                {
                    Vector3 lastDirection = (points[points.Count - 1] - points[points.Count - 2]).normalized;
                    return target + lastDirection * remaining;
                }

                segment = 0;
            }
        }

        return target;
    }

    private static Vector3 ClosestOnSegment(Vector3 position, Vector3 from, Vector3 to)
    {
        Vector3 along = to - from;
        float lengthSquared = along.sqrMagnitude;

        if (lengthSquared < 0.0001f)
        {
            return from;
        }

        float t = Mathf.Clamp01(Vector3.Dot(position - from, along) / lengthSquared);
        return from + along * t;
    }

    private static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value.normalized;
    }
}
