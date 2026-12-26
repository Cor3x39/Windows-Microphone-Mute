# Windows-Microphone-Mute

A microphone toggle application written in C# using Windows Forms for Windows 11. It mutes active audio inputs via the Windows Core Audio API. It does not record microphone audio.

## Usage

- Open **Windows-Microphone-Mute.exe** and click the **Mute all microphones** button. Use the **Unmute** button to re-enable them.
- If the microphone usage icon appears in the taskbar, click it or press **Ctrl + Alt + M**. The icon turns red when muted.
- Closing the window keeps the program running in the background. Re-open the application to access the control window again.
- To exit the program completely, right-click the icon and select **Exit**. The program will attempt to unmute any inputs it previously muted.

## Building

Open the `Windows-Microphone-Mute.csproj` file in Visual Studio with the **.NET desktop development** workload and the **.NET Framework 4.8 Developer Pack** installed. Select the "Release" configuration and build the project. The output will be generated at `bin\Release\Windows-Microphone-Mute.exe`.

If .NET Framework 4.8 is installed on a 64-bit Windows system, you can also build the project via PowerShell from within the project folder:

```powershell
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\MSBuild.exe" .\Windows-Microphone-Mute.csproj /p:Configuration=Release "/p:FrameworkPathOverride=$fx"
```

## Automatic Startup

Open the `shell:startup` folder by pressing **Win + R** and entering the command. Add a shortcut for `Windows-Microphone-Mute.exe` to this folder. In the shortcut's properties, append a space followed by `--startup` to the end of the file path in the **Target** field. This ensures that the control window does not appear upon login. To disable automatic startup, delete this shortcut.

## Limitations

The program does not modify Windows privacy permissions. Some applications running in a special mode may bypass software-based muting. Virtual audio inputs are also muted. Since the program periodically checks for newly activated inputs while running, there may be a slight delay.

The taskbar button utilizes Windows accessibility labels in both Turkish and English. If the icon is not detected—depending on your Windows version or language—please use the control window instead. Additionally, the global shortcut may fail to trigger if it is already in use by another application.