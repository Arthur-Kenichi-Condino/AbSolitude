---
uid: input-system-get-started-player-input-component
---

# Get started with the Player Input component

Add a Player Input component to a GameObject, and choose how it notifies your scripts about input.

## Set up a Player Input component


To set up a Player Input component:

1. Add a **Player Input** component to a GameObject. This is usually the GameObject that represents the player in your game. For more information, refer to [how to add components to GameObjects](https://docs.unity3d.com/Manual/UsingComponents.html).
2. Assign your [action asset](action-assets.md) to the **Actions** field.

    If you assign the default project-wide action asset, named `InputSystem_Actions`, the **Inspector** window displays a warning. The Input System enables all the action maps in the project-wide asset by default, so more maps are active than the one that the Player Input component uses. When you assign the project-wide asset, disable the action maps that the Player Input component doesn't use in `Start()`. If a UI Input Module also uses the project-wide asset, keep its **UI** action map enabled.
3. In **Default Map**, select the action map for gameplay, such as **Player**. The component enables this map and switches away from it when you call `SwitchCurrentActionMap`.
4. In **Behavior**, select how the component notifies your scripts when actions are triggered.

    The behavior you select determines how you implement the methods that respond to your actions. For more information, refer to [Select a notification behavior](select-notification-behavior.md).

    ![The Behavior setting of the Player Input component in the Inspector window](Images/PlayerInputNotificationBehaviors.png)

## Additional resources

* [About the Player Input component](about-player-input-component.md)
* [The Player Input component](player-input-component.md)
* [Debug the Player Input component](debug-player-input-component.md)
