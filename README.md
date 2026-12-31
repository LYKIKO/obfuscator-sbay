JS & CSS Obfuscator

A Windows desktop app for obfuscating JavaScript and minifying CSS. Process a single snippet or an entire folder while keeping the original filenames and directory structure. Files are processed locally, and the desktop app works without a browser.

## Quick start

1. Install [Node.js](https://nodejs.org/) with npm. Use an LTS release.
2. Download the repository as a ZIP and extract it to a writable folder on 64-bit Windows.
3. Double-click `run.bat` in the extracted folder.

On first launch, the script downloads dependencies with npm and builds `Obfuscator.exe` using the .NET Framework 4.x C# compiler. The first install needs an internet connection. On later launches, `run.bat` checks that both processing engines load, repairs missing or broken dependencies, and rebuilds the app if `Desktop.cs` has changed.

Keep the executable with the project files. The app uses Node.js, `worker.cjs`, and the installed dependencies at runtime.

## Process a folder

1. Open **Folder** and click **Browse folder**. Select the folder you want to process.
2. Check **JavaScript**, **CSS**, or both. Uncheck individual files to skip them.
3. For JavaScript, choose **Browser** or **Node.js** and a protection level. Start with **Recommended**.
4. Check the output location. Use **Change** to choose another destination or **Reset** to restore the default.
5. Click **Obfuscate all**. Review each file’s status, then click **Open folder** to see the results.

### Output example

Selecting the `event` folder with both file types enabled produces these paths.

| Source | Default output |
| --- | --- |
| `event/theme_2027.js` | `outputs/event/theme_2027.js` |
| `event/styles/theme.css` | `outputs/event/styles/theme.css` |
| `event/lib/helpers.cjs` | `outputs/event/lib/helpers.cjs` |

The default `outputs` folder sits beside `run.bat`. The selected folder’s name is included even when you choose a custom destination.

> **Existing outputs are replaced** when their paths match processed files. Skipping a file leaves any previous output in place. Use a separate output folder to keep the source tree clean.

### Which files are included?

- **JavaScript** processes `.js` and `.cjs` files. The five levels are Low, Recommended, Medium, High, and Extreme. Test the output in your target environment, especially at higher levels.
- **CSS** removes unnecessary formatting while keeping class and ID names intact. JavaScript protection levels have no effect on CSS.
- Folder scans skip files over 5 MB, files ending in `.obf.js`, `.obf.cjs`, or `.obf.css`, and directories such as `node_modules`, `.git`, and the default output folder.
- Other assets, including HTML, images, and fonts, are not copied. Keep them in the expected relative locations when deploying the processed files.

## Process a single file

Open **Single file** and click **Open file**, or select **JS** or **CSS** and paste code into **Source**. Click **Obfuscate**, then use **Copy** or **Save as...** in the result pane.

Press **Ctrl + Tab** to switch between Folder and Single file.

## Development

Run these commands from the project directory.

| Command | Purpose |
| --- | --- |
| `npm ci --ignore-scripts` | Install the versions recorded in `package-lock.json`. |
| `npm run build` | Rebuild the Windows executable after editing `Desktop.cs`. Close the app first. |
| `npm start` | Launch the desktop app through `run.bat`. |
| `npm run web` | Start the optional web interface at [localhost:3000](http://localhost:3000). |

The desktop interface uses Windows Forms. The processing engine uses [javascript-obfuscator](https://github.com/javascript-obfuscator/javascript-obfuscator) and [CSSTree](https://github.com/csstree/csstree).

## Troubleshooting

- **The pipe has been ended** or **Cannot find module**. Close the app and double-click `run.bat` in the project folder. Keep `worker.cjs`, `server.js`, and `levels.js` beside the executable. If installation fails, check the error in the command window.
- **Windows cannot find Node.js or npm.** Install Node.js with npm, reopen your terminal, and check `node --version` and `npm --version`.
- **The build cannot find the C# compiler.** Check that `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` exists. This is the compiler path used by `build.bat`.
- **No files appear.** Check the enabled file types, file extensions, and size limit. Select a source folder outside `outputs`.
