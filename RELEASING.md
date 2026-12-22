# Releasing

## Test builds for testers (pre-releases)
- A test build goes on GitHub as a **pre-release**: tag `vX.Y.Z-test`, title "<name> X.Y.Z (test)", the box
  **Set as a pre-release** ticked, a short text saying it is a test build and why.
- **Careful:** GitHub ticks **Set as the latest release** by itself. Untick it and tick **Set as a pre-release** -
  otherwise the test build *is* the latest release and every user is offered it (happened 2026-12-22 with
  v0.15.2-test, put right within minutes). After publishing, check that `releases/latest` still is the real release:
  `gh api repos/KOCH-Engineering/<repo>/releases/latest --jq .tag_name`
- Safe for users: the add-on's updater asks only for `releases/latest`, which never is a pre-release - nobody is
  offered a test build.
- The test build's version is not used again: the real release after it gets the next number (0.15.2 test -> 0.15.3),
  so a tester gets the real release by the normal update.
- When the real release is out, delete the pre-release (and its tag).

## Lessons learned (all four add-ons)

- **Ask the source first.** Before working something out (guessing from the ribbon, counting words), look for
  what knows the answer: an Alibre setting, an Alibre function, a file. Example: Alibre's language is
  `com.alibre.executive.locale.Localizer.getPreferredLocale()` ("enu", "deu" …) - 0.15.1/0.15.2 guessed it
  from the ribbon and got a German Alibre wrong. Work it out only when no source exists, and say so in the log.
- **Test the built DLL on real data before a build goes out** (tests/, e.g. tests/BuiltInNames in 3Dconnexion
  Keys). Reading the code is not testing it ("14 of 10" in a log, 2026-12-22).
- **A build goes to Henrik or a tester only when it is tested here first, or when its point is a new log line**
  that tells us something we cannot find out here.
- **When nothing happens, the log says why** ("Ribbon names: none taken - …"), so one log answers the question
  instead of several rounds with the user.
- **Pre-releases:** untick *Set as the latest release*, tick *Set as a pre-release*, then check
  `releases/latest`. After the real release, delete the pre-release *and* its tag.
- **The installer never waits unseen** while Alibre runs: at most 10 s, then a message asking to close Alibre.
- **Every build message says whether Alibre must be closed** (core only: `/S /HOT` with Alibre open; loader:
  Alibre closed) and gives the full install command at the top.
