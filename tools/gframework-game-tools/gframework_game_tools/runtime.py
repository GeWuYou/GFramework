# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Task-owned foreground process receipts and guarded shutdown; no harness dependency."""
from __future__ import annotations

from contextlib import contextmanager
import errno
import hashlib
import json
import os
from pathlib import Path
import signal
import subprocess
import sys
import time
import uuid


_subreaper_pid: int | None = None


class OwnershipError(RuntimeError):
    """A receipt or process no longer belongs to the selected task."""


def _windows_parent(handle, pid: int) -> int:
    """Read InheritedFromUniqueProcessId from the same handle used for GetProcessTimes."""
    import ctypes
    from ctypes import wintypes

    class BasicInfo(ctypes.Structure):
        _fields_ = [("exit_status", wintypes.LONG), ("peb", ctypes.c_void_p),
                    ("affinity", ctypes.c_size_t), ("priority", wintypes.LONG),
                    ("process_id", ctypes.c_size_t), ("parent", ctypes.c_size_t)]

    try:
        query = ctypes.WinDLL("ntdll").NtQueryInformationProcess
    except (AttributeError, OSError) as error:
        raise OwnershipError("No process ancestry information available.") from error
    query.argtypes = [wintypes.HANDLE, wintypes.ULONG, ctypes.POINTER(BasicInfo),
                      wintypes.ULONG, ctypes.POINTER(wintypes.ULONG)]
    query.restype = wintypes.LONG
    info = BasicInfo()
    length = wintypes.ULONG()
    status_code = query(handle, 0, ctypes.byref(info), ctypes.sizeof(info), ctypes.byref(length))
    if status_code != 0 or length.value != ctypes.sizeof(info) or info.process_id != pid:
        raise OwnershipError("Cannot verify the parent of this Windows process.")
    return info.parent


def _windows_process(pid: int, *, include_exited: bool = False, stop_identity: str | None = None,
                     table: dict[int, tuple[int, str]] | None = None) -> str | None:
    """Check birth time and optionally terminate using one pinned kernel handle."""
    import ctypes
    from ctypes import wintypes
    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
    kernel.OpenProcess.restype = wintypes.HANDLE
    kernel.CloseHandle.argtypes = [wintypes.HANDLE]
    kernel.GetExitCodeProcess.argtypes = [wintypes.HANDLE, ctypes.POINTER(wintypes.DWORD)]
    kernel.GetProcessTimes.argtypes = [wintypes.HANDLE, *([ctypes.POINTER(wintypes.FILETIME)] * 4)]
    kernel.TerminateProcess.argtypes = [wintypes.HANDLE, wintypes.UINT]
    access = (0x0400 if table is not None else 0x1000) | (0x0001 if stop_identity is not None else 0)
    handle = kernel.OpenProcess(access, False, pid)
    if not handle:
        if ctypes.get_last_error() == 87:
            return None
        raise OwnershipError("Cannot verify Windows process ownership.")
    try:
        code = wintypes.DWORD()
        if not kernel.GetExitCodeProcess(handle, ctypes.byref(code)):
            raise OwnershipError("Cannot verify Windows process lifetime.")
        if code.value != 259 and not include_exited:
            return None
        creation, exit_time, system, user = (wintypes.FILETIME() for _ in range(4))
        if not kernel.GetProcessTimes(handle, ctypes.byref(creation), ctypes.byref(exit_time),
                                      ctypes.byref(system), ctypes.byref(user)):
            raise OwnershipError("Cannot read Windows process creation time.")
        identity = str((creation.dwHighDateTime << 32) | creation.dwLowDateTime)
        if table is not None:
            table[pid] = (_windows_parent(handle, pid), identity)
        if stop_identity == identity and not kernel.TerminateProcess(handle, 1):
            raise OwnershipError("Failed to stop the verified Windows process.")
        return identity
    finally:
        kernel.CloseHandle(handle)


def _terminate_owned(pid: int, identity: str) -> None:
    """Never send a signal through a reusable numeric PID."""
    if os.name == "nt":
        _windows_process(pid, stop_identity=identity)
        return
    if not hasattr(os, "pidfd_open") or not hasattr(signal, "pidfd_send_signal"):
        raise OwnershipError("Stopping an owned process requires kernel pidfd support.")
    try:
        handle = os.pidfd_open(pid)
        try:
            if process_identity(pid) == identity:
                signal.pidfd_send_signal(handle, signal.SIGTERM)
        finally:
            os.close(handle)
    except ProcessLookupError:
        return
    except OSError as error:
        raise OwnershipError("Cannot signal the verified process through its pidfd.") from error


def _linux_stat(path: Path) -> tuple[bytes, int, str]:
    """Parse only the suffix after comm, which may contain arbitrary bytes and parentheses."""
    _, separator, suffix = path.read_bytes().rpartition(b")")
    fields = suffix.split()
    if not separator or len(fields) < 20 or not fields[1].isdigit() or not fields[19].isdigit():
        raise ValueError("Malformed proc stat record")
    return fields[0], int(fields[1]), fields[19].decode("ascii")


def supports_owned_receipts() -> bool:
    """Return True when this platform supports PID-reuse-safe owned process receipts."""
    return os.name == "nt" or sys.platform.startswith("linux")


def process_identity(pid: int, *, include_exited: bool = False) -> str | None:
    """Identify a particular process creation, protecting against PID reuse."""
    if os.name == "nt":
        return _windows_process(pid, include_exited=include_exited)
    if not sys.platform.startswith("linux"):
        raise OwnershipError("Owned native process receipts currently support Linux/WSL and Windows.")
    try:
        # /proc starttime is stable for this PID creation, unlike process names.
        state, _, birth = _linux_stat(Path(f"/proc/{pid}/stat"))
        return None if state == b"Z" and not include_exited else birth
    except (FileNotFoundError, ProcessLookupError):
        # Linux can report ESRCH if a process exits after its stat file was opened.
        return None
    except (PermissionError, ValueError) as error:
        raise OwnershipError("Cannot verify native process ownership.") from error


def receipt_path(root: Path) -> Path:
    return root / ".local" / "runtime.json"


def task_identity(*, require_explicit: bool = False) -> str:
    """Resolve the active task identity from PREVIEW_TASK_ID."""
    raw = os.environ.get("PREVIEW_TASK_ID")
    if raw is None:
        if require_explicit:
            raise OwnershipError("PREVIEW_TASK_ID is required to bind a managed checkout; pass a non-empty task identity.")
        return "standalone"
    if not raw.strip() or raw != raw.strip():
        raise OwnershipError("PREVIEW_TASK_ID must be non-empty without leading or trailing whitespace; unset it for standalone mode.")
    if require_explicit and raw == "standalone":
        raise OwnershipError("PREVIEW_TASK_ID cannot be 'standalone' when binding a managed checkout.")
    return raw


def read_receipt(root: Path) -> dict | None:
    path = receipt_path(root)
    if not path.exists():
        return None
    data = json.loads(path.read_text(encoding="utf-8"))
    if data.get("schema") != 1 or not isinstance(data.get("instance"), str) or not data["instance"]:
        raise OwnershipError("Runtime receipt has an unsupported or incomplete identity.")
    if data.get("checkout") != str(root.resolve()):
        raise OwnershipError("Runtime belongs to another checkout; preserve its receipt.")
    current_task = task_identity()
    recorded_task = data.get("task")
    if recorded_task != current_task:
        # Pool slots retain ignored files. A proved, resource-free tombstone cannot
        # own the next lease; do not rewrite it during a read-only status query.
        if data.get("status") == "destroyed" and data.get("resources_created") is False:
            return None
        if current_task == "standalone":
            raise OwnershipError(
                f"Runtime checkout is owned by task {recorded_task!r}, but PREVIEW_TASK_ID is not set "
                "(standalone mode); run with matching PREVIEW_TASK_ID."
            )
        raise OwnershipError(
            f"Runtime belongs to another task (recorded={recorded_task!r}, current={current_task!r}); "
            "use its original task identity."
        )
    return data


@contextmanager
def state_lock(root: Path, *, timeout: float = 10.0):
    """Serialize admissions and receipt mutations across independent callers.

    Status remains read-only and uses atomic receipt replacement. Only mutation
    opens this stable lock inode; it is never replaced or deleted while in use.
    """
    directory = receipt_path(root).parent
    directory.mkdir(parents=True, exist_ok=True)
    with (directory / "runtime.lock").open("a+b") as lock:
        if os.name == "nt":
            import msvcrt
            # Windows locks a byte range; one byte must exist before acquisition.
            lock.seek(0, os.SEEK_END)
            if lock.tell() == 0:
                lock.write(b"0")
                lock.flush()
            lock.seek(0)
            deadline = time.monotonic() + timeout
            while True:
                try:
                    msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
                    break
                except OSError as error:
                    if error.errno not in (errno.EACCES, errno.EAGAIN, errno.EDEADLK):
                        raise
                    if time.monotonic() >= deadline:
                        raise OwnershipError("Timed out waiting for the workspace lock.") from error
                    time.sleep(0.05)
            try:
                yield
            finally:
                lock.seek(0)
                msvcrt.locking(lock.fileno(), msvcrt.LK_UNLCK, 1)
        else:
            import fcntl
            fcntl.flock(lock.fileno(), fcntl.LOCK_EX)
            try:
                yield
            finally:
                fcntl.flock(lock.fileno(), fcntl.LOCK_UN)


def _write_receipt(root: Path, data: dict) -> None:
    """Atomically replace a receipt; the caller holds state_lock."""
    path = receipt_path(root)
    temporary = path.with_suffix(".tmp")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temporary.replace(path)


def write_receipt(root: Path, data: dict) -> None:
    """Write an explicit receipt under the same serialization as native launches."""
    with state_lock(root):
        _write_receipt(root, data)


def process_table() -> dict[int, tuple[int, str]]:
    """Read parent/creation identities; process names never confer ownership."""
    if os.name == "nt":
        import ctypes
        from ctypes import wintypes
        class Entry(ctypes.Structure):
            _fields_ = [("size", wintypes.DWORD), ("usage", wintypes.DWORD),
                        ("pid", wintypes.DWORD), ("heap", ctypes.c_size_t),
                        ("module", wintypes.DWORD), ("threads", wintypes.DWORD),
                        ("parent", wintypes.DWORD), ("priority", wintypes.LONG),
                        ("flags", wintypes.DWORD), ("exe", wintypes.WCHAR * 260)]
        kernel = ctypes.WinDLL("kernel32", use_last_error=True)
        kernel.CreateToolhelp32Snapshot.restype = wintypes.HANDLE
        kernel.Process32FirstW.argtypes = [wintypes.HANDLE, ctypes.POINTER(Entry)]
        kernel.Process32NextW.argtypes = [wintypes.HANDLE, ctypes.POINTER(Entry)]
        kernel.CloseHandle.argtypes = [wintypes.HANDLE]
        handle = kernel.CreateToolhelp32Snapshot(2, 0)
        if handle == ctypes.c_void_p(-1).value:
            raise OwnershipError("Cannot inspect owned process descendants.")
        result = {}
        try:
            entry = Entry(); entry.size = ctypes.sizeof(entry)
            more = kernel.Process32FirstW(handle, ctypes.byref(entry))
            while more:
                try:
                    _windows_process(entry.pid, table=result)
                except OwnershipError:
                    pass  # Unrelated protected system processes are outside our tree.
                more = kernel.Process32NextW(handle, ctypes.byref(entry))
            return result
        finally:
            kernel.CloseHandle(handle)
    result = {}
    for directory in Path("/proc").iterdir():
        if not directory.name.isdigit():
            continue
        try:
            state, parent, birth = _linux_stat(directory / "stat")
            if state != b"Z":
                result[int(directory.name)] = (parent, birth)
        except (FileNotFoundError, ProcessLookupError, PermissionError, ValueError):
            continue
    return result


def live_processes(data: dict) -> dict[int, str]:
    """Validate every saved creation identity before permitting a signal."""
    records = [{"pid": data.get("pid"), "identity": data.get("process_identity")},
               *data.get("children", [])]
    live = {}
    for item in records:
        pid, expected = item.get("pid"), item.get("identity")
        if not isinstance(pid, int) or not expected:
            continue
        identity = process_identity(pid)
        if identity == expected:
            live[pid] = identity
    if data.get("session_id") or data.get("supervisor_pid"):
        table = process_table()
        supervisor = data.get("supervisor_pid")
        supervisor_birth = data.get("supervisor_identity")
        supervised = (supervisor and supervisor_birth
                      and table.get(supervisor, (None, None))[1] == supervisor_birth)
        leader = data.get("pid")
        # Session membership is evidence only while the recorded leader can still
        # be verified. Once gone, rely on recorded children or the live supervisor.
        session = (sys.platform.startswith("linux") and leader in live
                   and data.get("session_id") == leader and table.get(leader, (None, None))[1] == live[leader])
        for pid, (parent, identity) in table.items():
            if pid == leader:
                continue
            if session:
                try:
                    if os.getsid(pid) == leader:
                        live[pid] = identity
                except ProcessLookupError:
                    continue
            if (supervised and parent == supervisor and data.get("process_identity")
                    and int(identity) >= max(int(data["process_identity"]), int(supervisor_birth))):
                live[pid] = identity
    return live


def status(root: Path) -> dict:
    """Read-only report, including proved descendants after an editor exits."""
    data = read_receipt(root)
    if data is None:
        task = task_identity()
        identity = hashlib.sha256((str(root.resolve()) + "|" + task).encode()).hexdigest()[:24]
        return {"schema": 1, "checkout": str(root.resolve()), "task": task,
                "instance": identity, "status": "stopped", "resources_created": False}
    if data.get("status") in ("destroyed", "bound"):
        return data
    if data.get("status") == "stopped" and not data.get("children"):
        return data
    if not isinstance(data.get("pid"), int) or not data.get("process_identity"):
        raise OwnershipError("Running receipt has no verifiable process identity.")
    return {**data, "status": "running" if live_processes(data) else "stopped"}


def bind(root: Path) -> dict:
    """Pre-bind a checkout to PREVIEW_TASK_ID so later mismatched launches fail fast."""
    task = task_identity(require_explicit=True)
    with state_lock(root):
        current = read_receipt(root)
        if current is not None and current.get("status") != "destroyed":
            return status(root)
        data = {"schema": 1, "checkout": str(root.resolve()), "task": task,
                "instance": uuid.uuid4().hex, "status": "bound", "resources_created": False}
        _write_receipt(root, data)
        return data


def started(root: Path, process: subprocess.Popen, **metadata) -> dict:
    """Atomically admit one native launch; legacy callers remain supported."""
    if _subreaper_pid == os.getpid():
        # An opted-in launcher must be dedicated to one session. Without its
        # identity the reparented children cannot be proved after editor exit.
        birth = process_identity(_subreaper_pid)
        if not birth or metadata.get("supervisor_pid") != _subreaper_pid or metadata.get("supervisor_identity") != birth:
            raise OwnershipError("A subreaper must register its own supervisor_pid and supervisor_identity.")
    with state_lock(root):
        previous = status(root)
        if previous["status"] == "running":
            raise OwnershipError("A task-owned preview is already running.")
        # Popen still owns an unreaped fast-exit child. Its zombie/Windows
        # handle retains a verifiable birth identity even after it stopped.
        identity = process_identity(process.pid, include_exited=True)
        data = {"schema": 1, "checkout": str(root.resolve()), "task": task_identity(),
                "instance": uuid.uuid4().hex, "status": "running" if identity else "stopped",
                "resources_created": True, "pid": process.pid, "process_identity": identity,
                "children": [], **metadata}
        _write_receipt(root, data)
        return data


def enable_subreaper() -> None:
    """Opt in from a dedicated launcher; started() then requires its PID and birth identity."""
    global _subreaper_pid
    if sys.platform.startswith("linux"):
        import ctypes
        if ctypes.CDLL(None, use_errno=True).prctl(36, 1, 0, 0, 0) != 0:
            raise OwnershipError("Cannot establish owned descendant supervision.")
        _subreaper_pid = os.getpid()


def refresh(root: Path, data: dict) -> dict:
    """Capture descendants while their parent creation remains verifiable."""
    with state_lock(root):
        current = read_receipt(root)
        if not current or current["instance"] != data["instance"] or current["status"] in ("destroyed", "stopped", "bound"):
            return current or data
        # Merge against authoritative current state under the lock, never a
        # stale polling snapshot that could drop children or revive a stop.
        live = live_processes(current)
        table = process_table()
        owned = dict(live)
        changed = True
        while changed:
            changed = False
            for pid, (parent, identity) in table.items():
                if pid in owned or parent not in owned:
                    continue
                # Windows keeps the original parent PID after exit. A surviving
                # child can predate the process now occupying that PID. Check
                # every edge, including grandchildren, before recording it.
                parent_birth = owned[parent]
                if table.get(parent, (None, None))[1] != parent_birth or int(identity) < int(parent_birth):
                    continue
                owned[pid] = identity
                changed = True
        children = {item["pid"]: item["identity"] for item in current.get("children", [])
                    if live.get(item["pid"]) == item["identity"]}
        children.update({pid: identity for pid, identity in owned.items() if pid != current.get("pid")})
        updated = {**current, "children": [{"pid": pid, "identity": identity} for pid, identity in children.items()]}
        if updated != current:
            _write_receipt(root, updated)
    return updated


def register_child(root: Path, instance: str, process: subprocess.Popen) -> dict:
    """Bind a bridge we just created before it can spawn detached services."""
    identity = process_identity(process.pid, include_exited=True)
    if not identity:
        raise OwnershipError("The newly created AI bridge has no verifiable birth identity.")
    with state_lock(root):
        current = status(root)
        if current["instance"] != instance or current["status"] != "running" or current.get("stop_requested"):
            raise OwnershipError("The owned editor changed or is stopping; no bridge was admitted.")
        current["children"] = [*current.get("children", []), {"pid": process.pid, "identity": identity}]
        _write_receipt(root, current)
    return current


def finished(root: Path, data: dict) -> None:
    """Never declare a dead parent stopped while recorded children are alive."""
    with state_lock(root):
        current = read_receipt(root)
        if current and current.get("instance") == data["instance"] and current.get("status") not in ("destroyed", "bound"):
            _write_receipt(root, {**current, "status": "running" if live_processes(current) else "stopped"})


def stop(root: Path, confirm: str | None, dry_run: bool = False, *, destroy: bool = False) -> dict:
    """Stop only saved process creations, retaining data for ordinary stop."""
    data = status(root)
    if dry_run:
        return {**data, "status": "planned"}
    if confirm != data["instance"]:
        raise OwnershipError("--confirm-instance must exactly match runtime-status.")
    # The session owner may concurrently finish. Serialize short receipt changes,
    # never the wait: its foreground finally block must be able to make progress.
    data = refresh(root, data) if data.get("status") == "running" else data
    with state_lock(root):
        current = status(root)
        if current["instance"] != confirm:
            raise OwnershipError("Runtime instance changed before cleanup.")
        if current.get("status") == "destroyed":
            return current
        data = {**current, "stop_requested": True}
        _write_receipt(root, data)
    live = live_processes(data) if data.get("status") == "running" else {}
    deadline = time.monotonic() + 10
    signalled = set()
    while live and time.monotonic() < deadline:
        for pid, identity in live.items():
            if (pid, identity) in signalled:
                continue
            _terminate_owned(pid, identity)
            signalled.add((pid, identity))
        time.sleep(0.05)
        data = refresh(root, data)
        if data["instance"] != confirm:
            raise OwnershipError("Runtime instance changed during cleanup.")
        if data.get("status") == "destroyed":
            return data
        live = live_processes(data)
    if os.name != "nt":
        for pid, _ in signalled:
            if pid != data.get("pid"):
                try:
                    os.waitpid(pid, os.WNOHANG)
                except ChildProcessError:
                    pass
    with state_lock(root):
        current = read_receipt(root)
        if not current or current["instance"] != confirm:
            raise OwnershipError("Runtime instance changed before cleanup.")
        if current.get("status") == "destroyed":
            return current
        if live_processes(current):
            raise OwnershipError("Owned processes did not stop; preserve the receipt for inspection.")
        next_status = "destroyed" if destroy else ("bound" if current.get("status") == "bound" else "stopped")
        result = {**current, "status": next_status,
                  "resources_created": False if destroy else current.get("resources_created", False)}
        _write_receipt(root, result)
    return result


def destroy(root: Path, confirm: str | None, dry_run: bool) -> dict:
    return stop(root, confirm, dry_run, destroy=True)


@contextmanager
def session_lock(root: Path):
    """Reserve this checkout through preparation, launch and foreground teardown."""
    directory = root / ".local"
    directory.mkdir(parents=True, exist_ok=True)
    with (directory / "session.lock").open("a+b") as handle:
        if os.name == "nt":
            import msvcrt
            if handle.seek(0, os.SEEK_END) == 0:
                handle.write(b"0"); handle.flush()
            handle.seek(0)
            try:
                msvcrt.locking(handle.fileno(), msvcrt.LK_NBLCK, 1)
            except OSError as error:
                raise OwnershipError("Another native session is preparing or running in this checkout.") from error
            try:
                yield
            finally:
                handle.seek(0); msvcrt.locking(handle.fileno(), msvcrt.LK_UNLCK, 1)
        else:
            import fcntl
            try:
                fcntl.flock(handle.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError as error:
                raise OwnershipError("Another native session is preparing or running in this checkout.") from error
            try:
                yield
            finally:
                fcntl.flock(handle.fileno(), fcntl.LOCK_UN)
