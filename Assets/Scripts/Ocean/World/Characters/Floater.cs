
using UnityEngine;

public class Floater : MonoBehaviour
{
    float y;

    [Header("References")]
    public WaveDeformer wave;
    public SpeedManager boat;

    [Header("Movement")]
    public float yOffset;
    public float speedMult;
    public float defaultSpeed;

    private void Update()
    {
        float waveValue = Mathf.Sin(
            transform.position.x * wave.frequency + wave.waveTime
        );

        y = waveValue * wave.amplitude;

        // Move boat vertically with waves
        transform.position = new Vector3(
            transform.position.x,
            y + yOffset,
            transform.position.z
        );

        // Calculate movement using total boat knots
        float boatKnots = boat != null ? boat.knots : 0f;

        float finalSpeed = defaultSpeed + (boatKnots * speedMult);

        transform.Translate(Vector2.left * finalSpeed * Time.deltaTime);
    }
}
