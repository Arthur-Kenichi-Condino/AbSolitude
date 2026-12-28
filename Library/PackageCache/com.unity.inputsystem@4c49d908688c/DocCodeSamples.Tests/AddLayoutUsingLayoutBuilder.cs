namespace DocCodeSamples.Tests
{
    using UnityEngine.InputSystem.Layouts;

    internal class AddLayoutUsingLayoutBuilder
    {
        InputControlLayout BuildLayout()
        {
            #region layoutBuilder
            var builder = new InputControlLayout.Builder()
                .WithName("MyDevice")
                .WithFormat("MDEV");

            builder.AddControl("button1")
                .WithLayout("Button")
                .WithByteOffset(0)
                .WithBitOffset(0);

            builder.AddControl("button2")
                .WithLayout("Button")
                .WithByteOffset(0)
                .WithBitOffset(1);

            builder.AddControl("dpad")
                .WithLayout("Dpad")
                .WithByteOffset(0)
                .WithBitOffset(2)
                .WithSizeInBits(4);

            builder.AddControl("dpad/up")
                .WithBitOffset(2);

            builder.AddControl("dpad/down")
                .WithBitOffset(3);

            builder.AddControl("dpad/left")
                .WithBitOffset(4);

            builder.AddControl("dpad/right")
                .WithBitOffset(5);

            builder.AddControl("stick")
                .WithLayout("Stick")
                .WithByteOffset(4)
                .WithFormat("VEC2");

            builder.AddControl("trigger")
                .WithLayout("Axis")
                .WithByteOffset(12)
                .WithFormat("BYTE");

            var layout = builder.Build();
            #endregion
            return layout;
        }
    }
}
