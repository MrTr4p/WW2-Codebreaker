# WW2 Codebreaker

A Unity project for a World War II cryptography game.

This is the starting project: it includes a main scene with a camera and light,
organized asset folders, and Git configuration. Gameplay has not been implemented.

## Open the project

Use **Unity 6.3 LTS — 6000.3.26f1**.

Open **WW2-Codebreaker** from Unity Hub. On this computer, you can also run:

```sh
cd ~/Personal/WW2-Codebreaker
unity-editor -projectPath .
```

The project files live at `/mnt/storage/omar/Personal/WW2-Codebreaker`;
`~/Personal/WW2-Codebreaker` is a shortcut to that folder.

Open `Assets/Scenes/Main.unity` to start working.

## Project layout

- `Assets/Scenes`: Unity scenes; `Main.unity` is included in the build scene list.
- `Assets/Scripts`: gameplay C# scripts.
- `Assets/Prefabs`: reusable game objects.
- `Assets/Art`: visual assets.
- `Assets/Audio`: sound effects and music.
- `Packages`: package manifest and lock file.
- `ProjectSettings`: shared Unity configuration.

Keep asset `.meta` files in Git alongside their assets. Unity is configured to
use visible metadata and text serialization. Generated caches, local editor
preferences, logs, and build output are excluded by `.gitignore`.

## Git and GitHub

The local repository uses the `main` branch. Git LFS is configured for common
binary artwork, model, audio, and video formats through `.gitattributes`.
Collaborators should install Git LFS before cloning, then run `git lfs install`
and `git lfs pull` if needed.

No GitHub remote has been created yet. When ready to publish, the following
command creates a **private** GitHub repository and pushes the current commits:

```sh
gh repo create ww2-codebreaker --private --source=. --remote=origin --push
```

Run that command from this project directory with GitHub CLI authenticated.
