# Frieren: Echoes of the Journey

A Unity group project. The Unity project is in `FrierenEchoesOfTheJourney/`.

## Open and run

1. Install **Unity 2019.4.41f2** through Unity Hub. Everyone should use this version.
2. Clone this repository, or use **Clone repository** in GitHub Desktop.
3. In Unity Hub, add the `FrierenEchoesOfTheJourney` subfolder as a project.
4. Open `Assets/Scenes/GuildHub/GuildHub.unity` and press **Play**.

The [project guide](FrierenEchoesOfTheJourney/README.md) covers controls, quests,
combat, inventory, saving, and the existing Unity verification commands.

## Working as a group

Each person uses their own GitHub account and their own clone of this repository.
The repository owner can invite groupmates in **Settings > Collaborators**.

Use a separate branch for each task and a pull request to combine completed work
into `main`. A pull request lets the group review changes before merging them.

Before starting a task, close Unity, commit any work you want to keep on its
current branch, then update `main` and create a new branch:

```sh
git switch main
git pull --ff-only
git switch -c groupmate/task-name
```

After editing and checking the project in Unity, close Unity and review the
changed files. Stage the intended files, commit them, and upload your branch:

```sh
git status
git add <files-you-changed>
git commit -m "Describe the change"
git push -u origin groupmate/task-name
```

Open a pull request on GitHub from that branch into `main`. After it is merged,
everyone can download the combined work:

```sh
git switch main
git pull --ff-only
```

These actions are also available in GitHub Desktop through **Fetch origin**,
**Pull origin**, **New branch**, **Commit**, **Push origin**, and **Create Pull
Request**. If Git reports a conflict or refuses to pull, keep your local work and
resolve the conflict before continuing.

## Unity collaboration rules

- Keep `Assets/`, `Packages/`, and `ProjectSettings/` in version control.
- Commit `.meta` files together with the assets they describe. Move or rename
  assets inside Unity so their references stay intact.
- Coordinate before editing the same scene or prefab at the same time.
- Keep **Visible Meta Files** and **Force Text** serialization enabled. These
  settings are already configured in the project.
- Generated folders such as `Library/` and `Temp/`, local save fixtures, builds,
  and old milestone ZIPs are excluded by `.gitignore`.
- Pull shared changes before starting work, and reopen Unity after updating.

Your group can keep using the same repository throughout development. Once a
groupmate's changes have been merged and pulled into a local copy, further work
can continue from those updated files.
