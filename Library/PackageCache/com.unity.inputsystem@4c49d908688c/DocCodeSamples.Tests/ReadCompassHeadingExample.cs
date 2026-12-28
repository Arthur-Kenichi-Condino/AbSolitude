using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that logs the compass heading when it changes by at least 1 degree.
/// </summary>
public class ReadCompassHeadingExample : MonoBehaviour
{
    /// <summary>
    /// Report the heading relative to true north instead of magnetic north.
    /// On Android, this needs a recent reading from the location sensor.
    /// </summary>
    public bool useTrueHeading;

    float m_LastHeading = -1;

    void OnEnable()
    {
        if (useTrueHeading && LocationSensor.current != null)
            InputSystem.EnableDevice(LocationSensor.current);
        if (CompassSensor.current != null)
            InputSystem.EnableDevice(CompassSensor.current);
    }

    void OnDisable()
    {
        if (CompassSensor.current != null)
            InputSystem.DisableDevice(CompassSensor.current);
        if (useTrueHeading && LocationSensor.current != null)
            InputSystem.DisableDevice(LocationSensor.current);
    }

    void Update()
    {
        var compass = CompassSensor.current;
        if (compass == null || !compass.enabled)
            return;

        // A negative accuracy means that the reading is unreliable.
        if (compass.headingAccuracy.ReadValue() < 0)
            return;

        // 0 is north, 90 is east, 180 is south, and 270 is west.
        var heading = useTrueHeading ? compass.trueHeading.ReadValue() : compass.magneticHeading.ReadValue();

        // Log the heading when it changes by at least 1 degree.
        if (m_LastHeading >= 0 && Mathf.Abs(Mathf.DeltaAngle(heading, m_LastHeading)) < 1f)
            return;

        m_LastHeading = heading;
        Debug.Log($"Heading: {heading:F0} degrees");
    }
}
