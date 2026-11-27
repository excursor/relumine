# Code signing policy

Relumine is free, open-source software published by VIGILANE P.S.A. under the [MIT License](LICENSE).

## Status

Releases are **not signed yet**. Relumine is applying for free code signing from the [SignPath Foundation](https://signpath.org) programme for open-source projects. Once the project is approved, Windows release files will carry this attribution:

> Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

Until then, Windows SmartScreen may warn when you start `Relumine.exe`.

## What gets signed

- `Relumine.exe` in `Relumine.zip` attached to [GitHub Releases](https://github.com/excursor/relumine/releases).

Every signed file is built by GitHub Actions (`.github/workflows/release.yml`) from a tagged commit of this public repository. Nothing built on a personal computer is signed.

## Team roles

| Role | Who |
|---|---|
| Authors (committers) | Igor Żuber ([@excursor](https://github.com/excursor)) |
| Reviewers | Igor Żuber ([@excursor](https://github.com/excursor)) |
| Approvers | Igor Żuber ([@excursor](https://github.com/excursor)) |

Changes from people outside the team (pull requests) are reviewed by a reviewer before merging. All team members use multi-factor authentication on GitHub and SignPath.

Every signing request is approved manually by an approver.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. It opens the project page in the browser only when the user asks for it in the About dialog.

## How signing will be added

After approval, a step in `release.yml` will use SignPath's GitHub Actions integration: it uploads the unsigned `Relumine.exe`, waits for the approved signature and packages the signed file into `Relumine.zip`.
