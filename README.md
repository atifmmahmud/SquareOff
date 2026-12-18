# KickOff

Turn-based 5-a-side soccer on a grid. Each side picks any five characters (ninja, pirate, samurai, sumo, monkey, bull, plus a goalkeeper) and plays on a 6 × 8 pitch. On your turn you move any of your pieces once each, then the ball carrier kicks with a spinning aim marker and a hold-to-charge power bar. Tackles and saves are weighted contests on the pieces' stats. Two players play online through Photon PUN 2. It's built in Unity as a top-down 2D game and ships as WebGL.

Play it at **https://albissus.ca/kickoff/**.

The repository is still named `SquareOff` (the project's working title).

## Requirements

- **Unity 6000.0.69f1** (install through Unity Hub, with the **WebGL Build Support** module)
- **Git LFS** (art, audio and fonts are stored in LFS)
- **GitHub CLI** (`gh`), logged in, for issues and pull requests
- Windows PowerShell 5.1 or PowerShell 7 for the scripts in `scripts/`

## Get the code

```powershell
git lfs install
git clone https://github.com/atifmmahmud/SquareOff.git
cd SquareOff
git switch develop
```

If you cloned before installing Git LFS, run `git lfs pull` to replace the pointer files with the real images and fonts.

### Git setup (once per clone)

`.gitattributes` sends `*.unity`, `*.prefab` and `*.asset` through Unity's YAML merge tool (`merge=unityyamlmerge`). Git doesn't know that tool until you configure it in your clone. Set `UNITY_EXE` and run the setup script:

```powershell
$env:UNITY_EXE = 'C:\Program Files\Unity\Hub\Editor\6000.0.69f1\Editor\Unity.exe'
./scripts/setup-git.ps1
```

Or set it by hand:

```sh
git config merge.unityyamlmerge.name "Unity SmartMerge (UnityYAMLMerge)"
git config merge.unityyamlmerge.driver '"C:/Program Files/Unity/Hub/Editor/6000.0.69f1/Editor/Data/Tools/UnityYAMLMerge.exe" merge -p %O %B %A %A'
git config merge.unityyamlmerge.recursive binary
```

Without this setting, git falls back to a normal text merge for those files.

## Open the project

1. In Unity Hub, choose **Add > Add project from disk** and select the repository folder.
2. Open it with **6000.0.69f1**. The first import builds `Library/` and takes a few minutes.
3. Open a scene and press Play. For now the prototype lives in `Assets/Scenes/Scn_Test.unity`. The project moves to `Assets/_Project/` in KO-003, and the playable scenes are added after that.

Unity writes `Library/`, `Temp/`, `Logs/`, `UserSettings/` and the `.csproj`/`.sln` files locally. They're ignored by git.

## Run the tests

EditMode tests run in Unity's **Test Runner** (Window > General > Test Runner).

From the command line (close the Unity Editor first, batchmode can't open a project that is already open):

```powershell
./scripts/run-tests.ps1
```

## Build for WebGL

```powershell
./scripts/build-webgl.ps1
```

The build goes to `Builds/WebGL/kickoff/` and uses the `Albissus-KickOff` WebGL template.

> `scripts/run-tests.ps1` and `scripts/build-webgl.ps1` arrive in task **KO-004**. Until that lands, run the tests from the Test Runner and build from **File > Build Profiles** in the Editor. Both scripts read the `UNITY_EXE` environment variable.

## How work is organised

- `docs/plan/ROADMAP.md`: every task (KO-###), its branch name, dependencies and "Done when".
- `docs/process/WORKFLOW.md`: branches (`main`, `develop`, `feature/KO-###-slug`, ...), commits, pull requests, review and releases.
- `docs/design/RULES.md`: the rules of play (added in KO-007).
- `docs/art/STYLE.md`: palette, team colours and sprite sizes (added in KO-008).

In short: branch from `develop`, one task per branch, Conventional Commits with the task ID (`feat(KO-014): lock piece on placement`), and open the PR into `develop` using `.github/pull_request_template.md`. `main` only receives tagged releases.
