namespace Unity.Entities.Hybrid.Tests.Baking
{
    public class Authoring_DerivedFromAbstract : Authoring_Abstract
    {
        public int Field2;
        public override void DoSomething() { UnityEngine.Debug.Log("Derived"); }
    }
}
