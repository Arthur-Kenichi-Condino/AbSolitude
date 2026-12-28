using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script that logs a message when the device orientation changes.
/// </summary>
public class DeviceOrientationChangeExample : MonoBehaviour
{
    UnityEngine.InputSystem.DeviceOrientation m_LastOrientation;

    void OnEnable()
    {
        if (DeviceOrientationSensor.current != null)
            InputSystem.EnableDevice(DeviceOrientationSensor.current);
    }

    void OnDisable()
    {
        if (DeviceOrientationSensor.current != null)
            InputSystem.DisableDevice(DeviceOrientationSensor.current);
    }

    void Update()
    {
        var sensor = DeviceOrientationSensor.current;
        if (sensor == null || !sensor.enabled)
            return;

        var orientation = sensor.orientation.ReadValue();
        if (orientation == m_LastOrientation)
            return;

        m_LastOrientation = orientation;
        Debug.Log($"Device orientation changed to {orientation}.");
    }
}
