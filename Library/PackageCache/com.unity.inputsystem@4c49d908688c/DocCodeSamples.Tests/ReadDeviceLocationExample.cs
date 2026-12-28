using UnityEngine;
using UnityEngine.InputSystem;
using LocationServiceStatus = UnityEngine.InputSystem.LocationServiceStatus;

/// <summary>
/// Example script that logs each new location reading from the device.
/// </summary>
public class ReadDeviceLocationExample : MonoBehaviour
{
    double m_LastTimestamp;

    void OnEnable()
    {
        // Referencing LocationSensor in code also makes sure that Android and iOS builds
        // include the location permission and usage description.
        var location = LocationSensor.current;
        if (location == null)
            return;

        InputSystem.EnableDevice(location);
    }

    void OnDisable()
    {
        if (LocationSensor.current != null)
            InputSystem.DisableDevice(LocationSensor.current);
    }

    void Update()
    {
        var location = LocationSensor.current;
        if (location == null || !location.enabled)
            return;

        // The location service starts asynchronously. Readings are valid only while it's running.
        var status = location.status;
        if (status == LocationServiceStatus.Failed)
        {
            Debug.LogWarning("The location service failed to start.");
            enabled = false;
            return;
        }
        if (status != LocationServiceStatus.Running)
            return;

        // Log each new reading once.
        var timestamp = location.timestamp.ReadValue();
        if (timestamp <= m_LastTimestamp)
            return;

        m_LastTimestamp = timestamp;
        Debug.Log($"Location: {location.latitude.ReadValue()}, {location.longitude.ReadValue()} " +
            $"(accuracy {location.horizontalAccuracy.ReadValue()} m)");
    }
}
