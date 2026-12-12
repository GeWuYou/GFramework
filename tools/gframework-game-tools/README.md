# GFramework game tools

Python 3.11+, standard library only. The game owns dev.py, export presets, process permissions,
smoke scenarios, success markers and pinned lockfiles. Use the standalone snapshot without a network
or source checkout at run time. From this directory, install in a clean game task branch with
python3 vendor.py /path/to/game/scripts --version 1.0.1 and repeat with --check to compare the
versioned source and SHA-256 manifest. Review the diff before committing. Change shared code here
and update the version for subsequent distributions.

Import gframework_game_tools.development for locked restore, build/test commands and isolated capture.
Set toolchain.CACHE_NAMESPACE at the game entrypoint before resolving tools. Use runtime only with
the explicit checkout root and instance receipt. Pass the game marker to export.run_export_smoke_impl.
Quality checks take an explicit project root. Run python3 -m unittest discover locally.
