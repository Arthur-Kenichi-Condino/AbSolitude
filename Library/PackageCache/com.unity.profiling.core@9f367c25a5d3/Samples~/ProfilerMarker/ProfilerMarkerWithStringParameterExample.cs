using Unity.Profiling;
using UnityEngine;


public class ProfilerMarkerWithStringParameterExample : MonoBehaviour
{
    public class MySystemClass
    {
        static readonly ProfilerMarker k_PreparePerfMarker = new ProfilerMarker("MySystem.Prepare");

        public void Prepare(string path)
        {
            k_PreparePerfMarker.Begin(path);
            Debug.Log("This code is being profiled");
            k_PreparePerfMarker.End();
        }
    }

    MySystemClass mySystem = new MySystemClass();

    void Update()
    {
        mySystem.Prepare("Assets/mypath");
    }
}
