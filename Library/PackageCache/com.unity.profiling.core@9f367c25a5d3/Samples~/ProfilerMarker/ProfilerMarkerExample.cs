using Unity.Profiling;
using UnityEngine;


public class ProfilerMarkerExample : MonoBehaviour
{
    public class MySystemClass
    {
        static readonly ProfilerMarker k_PreparePerfMarker = new ProfilerMarker("My Code");
        static readonly ProfilerMarker k_SimulatePerfMarker = new ProfilerMarker("My Code");

        public void UpdateLogic()
        {
            k_PreparePerfMarker.Begin();
            Debug.Log("This code is being profiled");
            k_PreparePerfMarker.End();

            using (k_SimulatePerfMarker.Auto())
            {
                Debug.Log("This code is being profiled");
            }
        }
    }

    MySystemClass mySystem = new MySystemClass();

    void Update()
    {
        mySystem.UpdateLogic();
    }
}
