#region boat
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Example script demonstrating reading a Vector2 action value via <c>PlayerInput</c>.
/// </summary>
public class Boat : MonoBehaviour
{
    void OnMove(InputValue value)
    {
        // The X value will be used to rotate the boat
        var stick = value.Get<Vector2>();
        var direction = stick.x;
        transform.Rotate(Vector3.up, direction);
        // To move the boat forwards, this code block uses the Y value of the stick
        var speed = stick.y;
        transform.Translate(new Vector3(0, 0, speed), Space.Self);
    }
}
#endregion

class ProcessorsExamples : MonoBehaviour
{
    void Start()
    {
        #region processors
        // This references the processor registered as "scale" and sets its "factor"
        // parameter (a floating-point value) to a value of 2.5.
        _ = "scale(factor=2.5)";

        // Multiple processors can be chained together. They are processed
        // from left to right.
        // Example: First invert the value, then normalize [0..10] values to [0..1].
        _ = "invert,normalize(min=0,max=10)";
        #endregion
    }
}

#region myvalueprocessor
/// <summary>
/// Example custom processor that adds a fixed offset to incoming float values.
/// </summary>
public class MyValueShiftProcessor : InputProcessor<float>
{
    /// <summary>
    /// Number to add to incoming values.
    /// </summary>
    [Tooltip("Number to add to incoming values.")]
    public float valueShift = 0;

    /// <summary>
    /// Adds <see cref="valueShift"/> to <paramref name="value"/>.
    /// </summary>
    /// <param name="value">Value to process.</param>
    /// <param name="control">Control from which the value originates.</param>
    /// <returns>The shifted value.</returns>
    public override float Process(float value, InputControl control)
    {
        return value + valueShift;
    }
}
#endregion
