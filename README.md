<<<<<<< HEAD
# JS & CSS Obfuscator
=======
JS & CSS Obfuscator
>>>>>>> 5f4f375e63a373eadf1b950e2c1a3c47a45e35fb

A Windows desktop app for obfuscating JavaScript and minifying CSS. Process a single snippet or an entire folder while keeping the original filenames and directory structure. Files are processed locally, and the desktop app works without a browser.

## Quick start

1. Install [Node.js](https://nodejs.org/) with npm. Use an LTS release.
<<<<<<< HEAD
2. Download the repository as a ZIP and extract it to a writable folder on 64-bit Windows.
3. Double-click `run.bat` in the extracted folder.

On first launch, the script downloads dependencies with npm and builds `Obfuscator.exe` using the .NET Framework 4.x C# compiler. The first install needs an internet connection.

Keep the executable with the project files. The app uses Node.js, `worker.cjs`, and the installed dependencies at runtime.
=======
2. Put `Obfuscator.exe` in a writable folder on 64-bit Windows. If you have the source code instead, double-click `run.bat` to build and launch the EXE.
3. Open `Obfuscator.exe` and wait for the first setup to finish. Use an internet connection for the initial download and npm install.

## Worker updates

The EXE can run on its own with Node.js and npm installed. On first launch it fetches `worker.cjs`, `server.js`, `levels.js`, `package.json`, and `package-lock.json` from [LYKIKO/obfuscator-sbay](https://github.com/LYKIKO/obfuscator-sbay/tree/main). Automatic setup accepts files matching the bundled copy. If GitHub is unavailable or the files have changed, setup uses the bundled version. npm still needs cached packages or network access.

Worker versions and their dependencies are stored under `%LOCALAPPDATA%\SbayObfuscator`. Subsequent launches use the installed copy offline. Your source files stay on your computer.

Click **Check for updates** in the header to check the repository's `main` branch or repair the installation. Review the list of changed files before approving new code. The app verifies downloaded files against the GitHub file IDs, installs locked packages with npm scripts disabled, and tests the worker in a separate directory before switching to it. Failed updates leave the current version active. This updates the processing files only. A desktop UI change requires a new EXE.
>>>>>>> 5f4f375e63a373eadf1b950e2c1a3c47a45e35fb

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

<<<<<<< HEAD
The default `outputs` folder sits beside `run.bat`. The selected folder’s name is included even when you choose a custom destination.
=======
The default `outputs` folder sits beside `Obfuscator.exe`. The selected folder’s name is included even when you choose a custom destination.
>>>>>>> 5f4f375e63a373eadf1b950e2c1a3c47a45e35fb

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
<<<<<<< HEAD
| `npm ci --ignore-scripts` | Install the versions recorded in `package-lock.json`. |
| `npm run build` | Rebuild the Windows executable after editing `Desktop.cs`. Close the app first. |
=======
| `npm ci --ignore-scripts` | Install dependencies in the checkout for the optional web interface. |
| `npm run build` | Rebuild the Windows executable and embed the current runtime files. Close the app first. |
>>>>>>> 5f4f375e63a373eadf1b950e2c1a3c47a45e35fb
| `npm start` | Launch the desktop app through `run.bat`. |
| `npm run web` | Start the optional web interface at [localhost:3000](http://localhost:3000). |

The desktop interface uses Windows Forms. The processing engine uses [javascript-obfuscator](https://github.com/javascript-obfuscator/javascript-obfuscator) and [CSSTree](https://github.com/csstree/csstree).

## Troubleshooting

<<<<<<< HEAD
=======
- **The pipe has been ended** or **Cannot find module**. Click **Check for updates** to test and repair the worker. If setup fails, check the connection to GitHub and the npm registry and retry.
>>>>>>> 5f4f375e63a373eadf1b950e2c1a3c47a45e35fb
- **Windows cannot find Node.js or npm.** Install Node.js with npm, reopen your terminal, and check `node --version` and `npm --version`.
- **The build cannot find the C# compiler.** Check that `%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe` exists. This is the compiler path used by `build.bat`.
- **No files appear.** Check the enabled file types, file extensions, and size limit. Select a source folder outside `outputs`.
