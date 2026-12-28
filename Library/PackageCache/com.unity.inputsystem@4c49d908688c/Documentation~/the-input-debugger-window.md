---
uid: input-system-debugger-window
---

# Input Debugger window reference

Explore the menus, tree items, and context menus of the Input Debugger window to find out why input doesn't work as you expect, such as when a device doesn't respond or an action doesn't trigger.

The **Input Debugger** window shows the current state of the Input System as a tree, including the enabled actions, users, devices, layouts, settings, and metrics. It shows the state of the Unity Editor, and can also show the devices of connected Players.

To open the **Input Debugger** window, go to **Window** > **Analysis** > **Input Debugger**.

![The Input Debugger window as it first opens, with the Options and Remote Devices menus in the toolbar and the Devices list expanded.](Images/InputDebuggerWindow.png)

## Toolbar

The toolbar contains the **Options** menu and the **Remote Devices** menu.

### Options menu

The following table describes the items in the **Options** menu. The first three items are settings that you turn on or off. A checkmark shows that a setting is on.

| **Item** | **Description** |
| :--- | :--- |
| **Add Devices Not Listed in 'Supported Devices'** | When on, the Editor adds all locally available devices, even if they aren't in the **Supported Devices** list in the Input System settings. This setting affects the Editor only. For more information, refer to [Supported devices](supported-devices.md). |
| **Enable Event Diagnostics** | When on, logs an error in the **Console** window when the Input System finds a problem with an input event. For example, the event is for a device that doesn't exist or is disabled, has an outdated timestamp, or has the wrong format for its device. |
| **Simulate Touch Input From Mouse or Pen** | When on, creates touchscreen input from mouse or pen input. While the **Device Simulator** view is active, this item is unavailable and its label ends with **(events suppressed by Device Simulator view)**. For more information, refer to [Simulate touches](simulate-touch-input.md). |
| **Paste Device Description as Device** | Adds a device from the device description in the clipboard. Appears only when the clipboard contains a device description, such as one that you copy with the **Copy Device Description** context menu item. |

### Remote Devices menu

The following table describes the items in the **Remote Devices** menu. To show the devices of a Player, the Player must be a Development Build that's connected to the Editor.

| **Item** | **Description** |
| :--- | :--- |
| **Show remote devices** | Shows or hides the devices of connected Players in the **Devices** list. A checkmark appears when remote devices are shown. When no Player is connected, this item is named **Show remote input devices** and is unavailable. |
| Connection targets | Lists the targets that the Editor can connect to: the Editor itself, running Players, and connected hardware such as mobile devices. These are the same targets as in the **Profiler** window. Select a target to connect to it and show its input devices. A checkmark shows the current connection, and targets that the Editor can't connect to are unavailable. |

## Input Debugger tree items

The tree contains the following items. Some items appear only in certain conditions, and some items show the number of entries they contain in parentheses, such as **Devices (5)**.

| **Item** | **Description** |
| :--- | :--- |
| **Actions** | Lists the enabled actions that don't belong to a user, and the controls they're bound to. Each action appears as its action map name and action name, followed by the name of its asset in parentheses. Actions that belong to a user appear under **Users** instead. Appears only when at least one such action exists. For more information, refer to [Debug an action](debug-action.md). |
| **Users** | Lists the current users, with their control scheme, paired devices, lost devices, and actions. Appears only when at least one `InputUser` exists, such as when you use `PlayerInput`. For more information, refer to [Debug users and PlayerInput](debug-users-playerinput.md). |
| **Devices** | Lists the devices in the Input System. If a device has usages, they appear in parentheses after its name. To open the device window for a device, double-click the device. For more information, refer to [Input Debugger device window reference](device-window-reference.md).<br/><br/>The list can also contain the following groups:<ul><li>**Local** and **Remote**: Separate the devices in the Editor from the devices of connected Players. **Remote** contains a group for each connected Player. Appear only when the list shows remote devices.</li><li>**Unsupported**: Lists devices that Unity detects but that no layout supports. Local devices only.</li><li>**Disconnected**: Lists devices that were disconnected. The Input System keeps these devices so that it can restore them if they reconnect. Local devices only.</li></ul> |
| **Layouts** | Lists the registered layouts in the following groups:<ul><li>**Controls**: Layouts for controls, such as buttons and sticks.</li><li>**Abstract Devices**: Device layouts that don't match a specific product, such as the layout for any gamepad.</li><li>**Specific Devices**: Device layouts for specific products, grouped by the type of device.</li></ul>For more information, refer to [Debug layouts](debug-layouts.md). |
| **Settings** | Displays the values of some of the current Input System settings, such as **Update Mode**, the default deadzone and interaction times, and **Supported Devices**. The name of the settings asset appears in parentheses. The values are always the Editor's settings, even when the window shows a connected Player's devices. For more information, refer to [Input settings](input-settings.md). |
| **Metrics** | Displays the memory size of the current input state, and the number of controls and layouts in the Input System. |

## Context menus

Devices, unsupported devices, and layouts have a context menu. To open it, right-click the item. The following table describes the items in the context menu for a device. The context menu for an unsupported device contains only **Copy Device Description**.

| **Item** | **Description** |
| :--- | :--- |
| **Open Device Debug View** | Opens the device window for the device. |
| **Copy Device Description** | Copies the description of the device to the clipboard, in JSON format. |
| **Remove Device** | Removes the device from the Input System. |
| **Disable Device** or **Enable Device** | Stops or resumes input processing for the device. |
| **Try to Sync Device** | Asks the device to send its current state, if the device supports it. |
| **Reset Device (Soft)** | Resets the device's controls to their default values, except controls that keep their value across resets, such as the pointer position. |
| **Reset Device (Hard)** | Resets all the device's controls to their default values. |

The following table describes the items in the context menu for a layout.

| **Item** | **Description** |
| :--- | :--- |
| **Copy Layout as JSON** | Copies the layout to the clipboard, in JSON format. |
| **Create Device from Layout** | Adds a device that uses the layout. Available only for device layouts. |
| **Generate Precompiled Layout** | Generates C# code for the layout, to make device creation faster. Unity prompts you to choose where to save the generated `.cs` file. Available only for device layouts. |

## Additional resources

- [Debug a device](debug-device.md)
- [Input Debugger device window reference](device-window-reference.md)
- [Debug an action](debug-action.md)
- [Debug layouts](debug-layouts.md)
- [Supported devices](supported-devices.md)
