# Product screenshots

Every product image of OpenNetMeter (website, README, Microsoft Store, social cards) is made by one command from one file:

```
powershell -ExecutionPolicy Bypass -File tools\OpenNetMeter.Screenshots\capture-screenshots.ps1
```

It draws the app's real views off screen, over demo data, as [shots.json](shots.json) describes. No window opens, no administrator rights are needed, and your own settings and usage data are not read or written. A run takes about a minute. Running it again without changing anything rewrites no file, so `git status` shows only real changes.

To hand this job to someone (or to an AI agent), give them this file. It is the whole procedure, and everything it names is in this folder: the script, `shots.json`, the hand-made images in `manual`, and the tool's code.

## What comes out

Everything goes to `Resources\screenshots`. Open `index.html` there to see every image on one page, with the website's numbered markers drawn on them.

| Folder | What it holds | Used by | In git |
| --- | --- | --- | --- |
| `raw` | Every scene, twice the on-screen size | the folders below | no |
| `site` | The website's images and `screenshots.json` (sizes and marker positions) | `-PublishSite` | no |
| `github` | Images sized for the README | nothing at the moment: the README links to the website's feature tour instead (see [README images](#readme-images)) | no |
| `store` | Store screenshots, 1920 x 1080, with a headline; `store\art` has the poster and box art, and `store\<language>` the screenshots in that language (made with `-Language`) | uploaded by hand in Partner Center | no |
| `social` | `website-card.png` (1200 x 630) and `github-preview.png` (1280 x 640) | uploaded by hand | no |

## Script options

| Option | What it does |
| --- | --- |
| `-Only summary,history` | Capture just those scenes, and the compositions that show them. |
| `-Language all` | Make the Store screenshots in the other languages instead (or name some: `-Language de,es`). See [Other languages](#other-languages). |
| `-PublishSite` | After a successful full run, copy `site` into the website repository. It commits nothing. |
| `-SitePath <folder>` | The website repository, when it is not `..\OpenNetMeter-Site`. |
| `-Describe` | Also print what each captured scene shows that a pin can point at. |
| `-List` | Print the scenes and compositions, and stop. |
| `-Open` | Open `index.html` when done. |

## Release checklist

The images show the app as it is in the source, so they must not reach the website or the Store before that version is released: readers would take them for the version they can install.

1. Run the script. Look over `Resources\screenshots\index.html`.
2. Website: run the script with `-PublishSite`, then review, commit and deploy the website repository as usual. If the release added a control that the feature tour should explain, see [Markers](#markers-pins).
3. Microsoft Store: run the script with `-Language all` too. In Partner Center, replace the English listing's screenshots with `store\01-...png` onward, in that order, and each other language's with `store\<language>\01-...png` onward.
4. GitHub social preview (repository Settings, Social preview): upload `social\github-preview.png` when it has changed.
5. If the tray menu, the widget inside the real taskbar or the notification changed, redo the [hand-made images](#hand-made-images).

## README images

The README shows no screenshots. It links to the website's feature tour (https://opennetmeter.com/features), which has them all and is updated with each release, so the README has nothing to keep current. The `github` folder is still made, but nothing uses it and it is not in git.

To show images in the README after all, let git keep `Resources\screenshots\github` (it is ignored in `.gitignore`), commit it with the release, and put this under `## Usage/Examples` in [README.md](../../README.md), above the link to the feature tour:

```html
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Resources/screenshots/github/summary-dark.png">
  <img src="Resources/screenshots/github/summary-light.png" width="800" alt="The Summary tab: session and weekly usage, per-app usage, and a live speed chart">
</picture>

| History | Usage limit |
| --- | --- |
| <picture><source media="(prefers-color-scheme: dark)" srcset="Resources/screenshots/github/history-dark.png"><img src="Resources/screenshots/github/history-light.png" width="400" alt="The History tab: per-app usage for a date range"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="Resources/screenshots/github/usage-limit-dark.png"><img src="Resources/screenshots/github/usage-limit-light.png" width="400" alt="The usage limit settings, with the early warning showing"></picture> |

The mini widget in the taskbar:

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Resources/screenshots/github/taskbar-widget-dark.png">
  <img src="Resources/screenshots/github/taskbar-widget-light.png" width="201" alt="The mini widget in the taskbar, showing download and upload speed and totals">
</picture>
```

The translated READMEs would use the same block with the alt texts and headings translated; the images themselves are in English.

## Adding or changing an image

Edit [shots.json](shots.json) and run the script. Comments and trailing commas are allowed in the file. A misspelled field stops the run with a message instead of being ignored.

### A scene

A scene is one state of the app, captured in one or both themes as `raw\<id>-<theme>.png`.

```jsonc
{
  "id": "history",                       // also the file name
  "title": "History tab, the last 30 days by download",
  "themes": ["light", "dark"],
  "for": ["site", "github"],             // copy it to these folders too; leave out for raw only
  "state": { "tab": "history", "historyDays": 30, "sort": "Download" }
}
```

| Scene field | Meaning |
| --- | --- |
| `view` | `main` (the main window, the default), `widget` (the floating mini widget), `taskbarWidget` (the mini widget as drawn in the taskbar, on a taskbar-coloured strip), `htmlReport` (the exported report, drawn by Edge), `manual` (a hand-made image). |
| `themes` | `light`, `dark` or both. |
| `for` | `site` and/or `github`. |
| `scale` | Pixels per on-screen pixel for this scene, when the manifest's `scale` (2) is not enough. The Store's taskbar image uses 5. |
| `pins` | The website's numbered markers; see below. |
| `file` | For a `manual` view: the image, relative to this folder. `{theme}` stands for light or dark. |

| `state` field | Meaning |
| --- | --- |
| `tab` | `summary`, `history` or `settings`. |
| `size` | Window size `[width, height]` in on-screen pixels. The app's minimum is 800 x 580. For an HTML report it is the page size. |
| `connected` | `false` shows the app with no network. |
| `ticks` | Seconds of live traffic played before the capture (50 unless given). |
| `recording`, `recordingSeconds` | `running`, `results` (the results dialog is open) or `last` (the "Last result" link shows), and how long it has been recording. |
| `search` | Text typed in the tab's "Find process" box. |
| `sort`, `sortDescending` | Column to sort by. Summary: `Name`, `CurrentDownload`, `CurrentUpload`, `TotalDownload`, `TotalUpload`. History: `Process`, `Download`, `Upload`. |
| `about`, `confirmDelete` | The About dialog, or the "delete all data" confirmation, is open. |
| `historyDays`, `historyProfile` | History and HTML report: how many days back, and which network. |
| `scroll`, `fit` | Settings: how far down the page is scrolled (0 to 1), or `fit: true` to make the window as tall as the whole page. |
| `settings` | Any of the app's settings that differ from a fresh install, by their names in [AppSettings.cs](../../OpenNetMeter/Compat/Properties/AppSettings.cs), for example `{ "UsageLimitEnabled": true, "UsageLimitAmount": 60 }`. |
| `vertical`, `taskbarThickness`, `margin` | Taskbar widget: a left or right taskbar, its thickness, and how much taskbar shows around the widget. |

The manifest's own fields: `now` (the moment the demo world is frozen at; changing it changes every image), `culture` (date and number formats), `scale`, `adapter` (the demo network's name) and `logo`.

### Markers (pins)

The website's feature tour draws numbered markers on its images. Their text is in the website (`app\features\page.tsx`, the `...Legend` lists); where they sit comes from here, so they follow the controls when the layout changes.

```jsonc
"pins": [
  { "n": 1, "on": "text:Summary" },                                   // just left of that text
  { "n": 3, "on": "text:Connected*", "at": [1, 0.5], "offset": [18, 0] },  // just right of it
  { "n": 12, "on": "type:SpeedChart", "at": [0.4, 0.12], "offset": [0, 0] },
  { "n": 5, "x": 88.5, "y": 38.7 }                                     // a fixed place, in percent
]
```

- `on` names the control: `text:` (what it shows; `Connected*`, `*Stop` and `*of*` match a start, an end and a part, for texts that hold data), `name:` (its `x:Name`) or `type:` (its class). When several match, `#2` at the end picks the second in reading order.
- `at` is where on the control, as fractions of its width and height (`[0, 0.5]` unless given). `offset` moves from there in on-screen pixels (`[-18, 0]` unless given).
- Run the script with `-Only <scene> -Describe` to list everything a scene shows that `on` can name.
- An HTML report or a hand-made image has no controls, so its pins are fixed `x` and `y`.
- A pin whose control is gone stops the run and says which one.

To explain a new control on the website: add a pin with the next number here, add the legend entry with the same number in the website's `page.tsx`, and run with `-PublishSite`.

### A composition

A composition puts captured images on the brand background with a headline. Its `id` is also its file: `store/01-summary` becomes `store\01-summary.png`.

```jsonc
{
  "id": "store/01-summary", "size": [1920, 1080], "layout": "side", "shots": ["summary-light"],
  "headline": "See what is using your internet",
  "text": "Live download and upload speed, and how much data each app has used, updated every second."
}
```

`layout` is `side` (text left, one image right), `stack` (text on top, images under it) or `logo` (logo and name, for Store art). `shots` are raw images as `<scene id>-<theme>`. An image is never drawn larger than its own pixels; when a small scene should fill the picture, give that scene a larger `scale`.

The Store accepts PNG screenshots of at least 1366 x 768 and shows them in the order uploaded. The poster (720 x 1080) and box art (1080 x 1080) are optional Store logos; the logo's largest drawing is 256 pixels, which is why they are not made at the larger sizes the Store also accepts.

### Other languages

The Store has a listing per language, and each wants its own screenshots. `-Language all` makes them: the same scenes with the app in that language, under a translated headline, as `store\<code>\01-summary.png` and so on. Its captures go to `raw\<code>`. The English images are not touched by such a run, and a plain run leaves the languages' folders alone.

The languages are in `"languages"` at the top of shots.json, each with the Windows region whose date and number formats its images use:

```jsonc
"languages": { "de": "de-DE", "es": "es-ES", "zh-Hans": "zh-CN" },
```

A composition is made in a language when it has words for it:

```jsonc
"translations": {
  "de": { "headline": "Ein Datenlimit festlegen", "text": "Ein tägliches oder monatliches Limit für ein Netzwerk, ..." }
}
```

- Use the app's own words for anything the image shows (a tab, a button, a setting); they are in `OpenNetMeter\Localization\Strings.<code>.resx`.
- A headline wraps between words only. Look at the result when a language has long words: the text column is about a third of the image.
- To add a language the app has gained: add it to `"languages"` and give the Store compositions their words in it.
- The website's and the README's images, the markers and the Store art exist in English only.

### Hand-made images

Three things are drawn by Windows, not by the app, so the tool cannot render them: the tray menu, the mini widget inside the real taskbar, and the usage-limit notification. They are captured by hand and kept in [manual](manual), and from there they go through the same pipeline as the rest.

1. Capture a tight region with Win+Shift+S. Crop out the clock, other tray icons and pinned apps.
2. Save it as `tools\OpenNetMeter.Screenshots\manual\<id>-<theme>.png`.
3. Add a scene with `"view": "manual"` and `"file": "manual/<id>-{theme}.png"` (see `tray-menu` in shots.json).

`tray-menu-light.png` there is the image the website already used. `limit-toast-warning-dark.png` and `limit-toast-reached-dark.png` are the usage limit's two notifications as Windows 10 shows them, cut from a run of 0.17.0 in a test VM with a 60 GB monthly limit (they are 364 pixels wide, at 100% scaling). The widget inside the real taskbar has no hand-made image yet.

## The demo data

Process names, daily amounts and the live traffic are in [DemoData.cs](DemoData.cs). They are generated from a fixed seed, so they are the same on every run and every PC. Process icons are neutral letter tiles, not the real apps' logos, so the images carry nobody's trademark.

## When code is needed

Most changes are a manifest edit. These need a developer or an agent in this folder:

- A scene needs a state the `state` fields cannot express (a new dialog, a new tab). Add a field to `SceneState` in `Manifest.cs` and act on it in `SceneRunner.cs`; it is usually under ten lines.
- Different demo processes or traffic: `DemoData.cs`.
- A new composition layout: `Composer.cs`.
- A new destination folder: `Manifest.Destinations` and `Outputs.cs`.

The tool reaches into the app through a few internal hooks that exist only for it: `AppClock` (frozen time), `Global.DataDirectoryOverride` (a throwaway data folder) and `EventLogger.Redirect`. When the app's startup or view models change shape, the tool may stop compiling; the script then fails at its build step.

## Troubleshooting

- **A scene FAILED.** The message names the scene. A pin that matches nothing is the usual cause after a UI change: run `-Only <scene> -Describe` and fix its `on`.
- **The HTML report scene fails.** It needs Microsoft Edge or Chrome. Set the `ONM_SCREENSHOT_BROWSER` environment variable to the browser's path when it is not found. A browser update can change this one image by a few pixels.
- **Every image changed.** `now`, `scale` or the demo data changed, or the fonts differ: the images are made on Windows with Segoe UI.
- **"app error" lines at the end.** The app logged an error while a scene played. The run counts as failed so that a broken screen is not published.
