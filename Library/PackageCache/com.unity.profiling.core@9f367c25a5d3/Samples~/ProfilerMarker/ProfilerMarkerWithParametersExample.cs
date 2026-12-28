using Unity.Profiling;
using UnityEngine;


public class ProfilerMarkerWithParametersExample : MonoBehaviour
{
    public class MySystemClass
    {
        static readonly ProfilerMarker<int> k_PreparePerfMarker = new ProfilerMarker<int>("MySystem.Prepare", "Objects Count");
        static readonly ProfilerMarker<float> k_SimulatePerfMarker = new ProfilerMarker<float>(ProfilerCategory.Scripts, "MySystem.Simulate", "Objects Density");

        public void UpdateLogic(int objectsCount)
        {
            k_PreparePerfMarker.Begin(objectsCount);
            Debug.Log("This code is being profiled");
            k_PreparePerfMarker.End();

            using (k_SimulatePerfMarker.Auto(objectsCount * 1.0f))
            {
                Debug.Log("This code is being profiled");
            }
        }
    }

    MySystemClass mySystem = new MySystemClass();

    void Update()
    {
        mySystem.UpdateLogic(42);
    }
}
