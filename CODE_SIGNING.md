# Code signing policy

Relumine is free, open-source software published by VIGILANE P.S.A. under the [MIT License](LICENSE).

## Status

- **Microsoft Store version** – signed by Microsoft when the Store publishes it. Its MSIX packages are built by GitHub Actions (`.github/workflows/build.yml`, `packaging/build-msix.ps1`) from this public repository and submitted to the Store by an approver.
- **`Relumine.zip`** from [GitHub Releases](https://github.com/excursor/relumine/releases) – **not code-signed**, so Windows SmartScreen may warn when you start `Relumine.exe`. In November 2026 the [SignPath Foundation](https://signpath.org) declined our application for free code signing because the project doesn't have enough public visibility yet. We may apply again later.

Every published file is built by GitHub Actions from a commit of this public repository. Nothing built on a personal computer is published.

## Team roles

| Role | Who |
|---|---|
| Authors (committers) | Igor Żuber ([@excursor](https://github.com/excursor)) |
| Reviewers | Igor Żuber ([@excursor](https://github.com/excursor)) |
| Approvers | Igor Żuber ([@excursor](https://github.com/excursor)) |

Changes from people outside the team (pull requests) are reviewed by a reviewer before merging. All team members use multi-factor authentication on GitHub.

Every release and every Store submission is approved manually by an approver.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. It opens the project page in the browser only when the user asks for it in the About dialog. See [Privacy](PRIVACY.md).
