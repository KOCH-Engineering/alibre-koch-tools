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
