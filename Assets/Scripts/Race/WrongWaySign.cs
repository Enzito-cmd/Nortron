using UnityEngine;

public class WrongWaySign : MonoBehaviour
{
    private const float ShowAfterSeconds = 1f;
    private const float MinSpeed = 2f;
    private const float BlinkSpeed = 8f;

    [SerializeField] private CanvasGroup sign;

    private float wrongSeconds;

    private void Awake()
    {
        sign.alpha = 0f;
    }

    private void Update()
    {
        UpdateWrongSeconds();
        sign.alpha = wrongSeconds < ShowAfterSeconds ? 0f : 0.75f + 0.25f * Mathf.Sin(Time.time * BlinkSpeed);
    }

    private void UpdateWrongSeconds()
    {
        BikeController bike = BikeController.Local;
        RaceManager raceManager = RaceManager.Instance;
        TrackPath path = TrackPath.Current;

        if (bike == null || raceManager == null || path == null || raceManager.State != RaceState.Racing)
        {
            wrongSeconds = 0f;
            return;
        }

        Vector3 velocity = bike.HorizontalVelocity;
        velocity.y = 0f;

        if (velocity.magnitude < MinSpeed)
        {
            return;
        }

        wrongSeconds = path.IsWrongWay(bike.transform.position, velocity.normalized) ? wrongSeconds + Time.deltaTime : 0f;
    }
}
