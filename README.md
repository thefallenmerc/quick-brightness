# Quick Brightness

[Download for Windows 11](https://quickbrightness.singhstack.in/QuickBrightness.exe) · [Homepage](https://quickbrightness.singhstack.in)

Quick Brightness adds a separate brightness card above Windows Quick Settings. It controls external monitors through DDC/CI. The Windows executable is unsigned.

Run QuickBrightness.exe from a permanent folder. The first launch adds Quick Brightness to the current user's Start menu. Run the same file again to reopen the slider. Only one instance runs at a time.

* Open Quick Settings using Win + A or the network and volume area. The utility watches for the English Windows shell panel and positions a separate slider above it. The card follows the visible panel and closes when it loses focus. If there is too little space above it, use the standalone Start menu view. Windows updates can change panel detection.
* Search Start for Quick Brightness to open the slider independently on the primary screen. Use the mouse, or use Left and Right while focused. Escape dismisses it.
* Click the cog by the brightness percentage in either view for Refresh, Start with Windows (optional), or Close. Close returns to brightness. The separate Quit app button at the bottom stops the utility. Start with Windows adds a per-user shortcut that runs quietly at sign-in. In standalone mode, press Ctrl+, to open settings, Space to toggle startup, and Escape to go back. With multiple extended displays, open the top selector to choose a monitor. The last selection is stored in %LOCALAPPDATA%\QuickBrightness\monitor.txt. When disconnected, the preferred display is remembered and the slider temporarily follows the local screen. Mirrored displays share a single Windows screen. In standalone mode use F4, arrows and Enter to select. Scroll longer lists. DDC/CI must be enabled in the monitor menu.
* To remove it, turn off Start with Windows, choose Quit app, remove Quick Brightness.lnk from shell:Programs and delete the executable.

No service, registry writes, administrator privileges or additional runtime download required on Windows 11. Build from source with build.ps1 using Windows PowerShell and the included Windows .NET Framework compiler.



## Website and release
The site directory is the static document root. To rebuild, run .\build.ps1 -Output site\QuickBrightness.exe and check the download size on the page. Run .\test.ps1 for app tests. With Playwright and Chrome installed, node check.cjs runs the browser tests. To regenerate the Windows icon after editing site/icon.svg, run node check.cjs --icon before building. Cloudflare publishes the contents of site on pushes to main. Commit the rebuilt site/QuickBrightness.exe with app changes. Use Compress-Archive -Path site\* -DestinationPath release\QuickBrightness-site.zip -Force for the deployment package.



