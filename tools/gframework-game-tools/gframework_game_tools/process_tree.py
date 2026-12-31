# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Cross-platform owned process-tree detection, Windows Job Object tracking, and safe teardown."""
from __future__ import annotations

import ctypes
import errno
import os
from pathlib import Path
import signal
import subprocess
import sys
import time
from typing import Any

from . import runtime

JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x00002000
JOB_OBJECT_BASIC_PROCESS_ID_LIST = 3
JOB_OBJECT_EXTENDED_LIMIT_INFORMATION = 9
ERROR_MORE_DATA = 234


class _WindowsProcessJob:
    """Thin stdlib ctypes wrapper for a Windows Job Object with KILL_ON_JOB_CLOSE."""

    def __init__(self, handle: int, kernel: Any) -> None:
        self._handle: int | None = handle
        self._kernel = kernel

    @classmethod
    def attach(cls, proc: subprocess.Popen[str]) -> _WindowsProcessJob | None:
        """Create a Job Object configured with KILL_ON_JOB_CLOSE and assign ``proc`` to it."""
        if os.name != "nt":
            return None
        proc_handle = getattr(proc, "_handle", None)
        if not isinstance(proc_handle, int) or proc_handle <= 0:
            return None
        try:
            from ctypes import wintypes

            class _IoCounters(ctypes.Structure):
                _fields_ = [
                    ("ReadOperationCount", ctypes.c_uint64),
                    ("WriteOperationCount", ctypes.c_uint64),
                    ("OtherOperationCount", ctypes.c_uint64),
                    ("ReadTransferCount", ctypes.c_uint64),
                    ("WriteTransferCount", ctypes.c_uint64),
                    ("OtherTransferCount", ctypes.c_uint64),
                ]

            class _BasicLimitInfo(ctypes.Structure):
                _fields_ = [
                    ("PerProcessUserTimeLimit", ctypes.c_int64),
                    ("PerJobUserTimeLimit", ctypes.c_int64),
                    ("LimitFlags", wintypes.DWORD),
                    ("MinimumWorkingSetSize", ctypes.c_size_t),
                    ("MaximumWorkingSetSize", ctypes.c_size_t),
                    ("ActiveProcessLimit", wintypes.DWORD),
                    ("Affinity", ctypes.c_size_t),
                    ("PriorityClass", wintypes.DWORD),
                    ("SchedulingClass", wintypes.DWORD),
                ]

            class _ExtendedLimitInfo(ctypes.Structure):
                _fields_ = [
                    ("BasicLimitInformation", _BasicLimitInfo),
                    ("IoInfo", _IoCounters),
                    ("ProcessMemoryLimit", ctypes.c_size_t),
                    ("JobMemoryLimit", ctypes.c_size_t),
                    ("PeakProcessMemoryUsed", ctypes.c_size_t),
                    ("PeakJobMemoryUsed", ctypes.c_size_t),
                ]

            kernel = ctypes.WinDLL("kernel32", use_last_error=True)
            kernel.CreateJobObjectW.argtypes = [wintypes.LPVOID, wintypes.LPCWSTR]
            kernel.CreateJobObjectW.restype = wintypes.HANDLE
            kernel.SetInformationJobObject.argtypes = [
                wintypes.HANDLE, ctypes.c_int, wintypes.LPVOID, wintypes.DWORD
            ]
            kernel.SetInformationJobObject.restype = wintypes.BOOL
            kernel.AssignProcessToJobObject.argtypes = [wintypes.HANDLE, wintypes.HANDLE]
            kernel.AssignProcessToJobObject.restype = wintypes.BOOL
            kernel.QueryInformationJobObject.argtypes = [
                wintypes.HANDLE, ctypes.c_int, wintypes.LPVOID, wintypes.DWORD, ctypes.POINTER(wintypes.DWORD)
            ]
            kernel.QueryInformationJobObject.restype = wintypes.BOOL
            kernel.TerminateJobObject.argtypes = [wintypes.HANDLE, wintypes.UINT]
            kernel.TerminateJobObject.restype = wintypes.BOOL
            kernel.CloseHandle.argtypes = [wintypes.HANDLE]
            kernel.CloseHandle.restype = wintypes.BOOL

            handle = kernel.CreateJobObjectW(None, None)
            if not handle:
                return None
            info = _ExtendedLimitInfo()
            info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
            if not kernel.SetInformationJobObject(
                handle, JOB_OBJECT_EXTENDED_LIMIT_INFORMATION, ctypes.byref(info), ctypes.sizeof(info)
            ):
                kernel.CloseHandle(handle)
                return None
            if not kernel.AssignProcessToJobObject(handle, int(proc_handle)):
                kernel.CloseHandle(handle)
                return None
            return cls(int(handle), kernel)
        except (OSError, AttributeError, TypeError, ValueError):
            return None

    def has_active_processes(self, *, exclude_pid: int | None = None) -> bool:
        """Return True if any active process (other than ``exclude_pid``) remains in this job."""
        if self._handle is None:
            return False
        try:
            from ctypes import wintypes

            capacity = 64
            for _ in range(3):
                class _ProcessIdList(ctypes.Structure):
                    _fields_ = [
                        ("NumberOfAssignedProcesses", wintypes.DWORD),
                        ("NumberOfProcessIdsInList", wintypes.DWORD),
                        ("ProcessIdList", ctypes.c_size_t * capacity),
                    ]

                buf = _ProcessIdList()
                returned = wintypes.DWORD(0)
                ok = self._kernel.QueryInformationJobObject(
                    self._handle,
                    JOB_OBJECT_BASIC_PROCESS_ID_LIST,
                    ctypes.byref(buf),
                    ctypes.sizeof(buf),
                    ctypes.byref(returned),
                )
                if not ok:
                    if ctypes.get_last_error() == ERROR_MORE_DATA:
                        capacity = max(capacity * 2, int(buf.NumberOfAssignedProcesses) + 8)
                        continue
                    return False
                listed = [int(buf.ProcessIdList[idx]) for idx in range(int(buf.NumberOfProcessIdsInList))]
                if any(pid != exclude_pid for pid in listed):
                    return True
                assigned = int(buf.NumberOfAssignedProcesses)
                excluded_count = 1 if (exclude_pid is not None and exclude_pid in listed) else 0
                return assigned > excluded_count
            return False
        except (OSError, AttributeError, TypeError, ValueError):
            return False

    def terminate(self) -> bool:
        """Atomically terminate every process currently assigned to this Job Object."""
        if self._handle is None:
            return False
        try:
            return bool(self._kernel.TerminateJobObject(self._handle, 1))
        except (OSError, AttributeError, TypeError, ValueError):
            return False

    def close(self) -> None:
        """Idempotently close the underlying Job Object handle."""
        handle = self._handle
        if handle is None:
            return
        self._handle = None
        try:
            self._kernel.CloseHandle(handle)
        except (OSError, AttributeError, TypeError, ValueError):
            pass


def _signal_posix_group(pid: int, sig: int) -> bool:
    try:
        os.killpg(pid, sig)
        return True
    except (ProcessLookupError, OSError):
        return False


def _posix_group_alive(pgid: int) -> bool:
    try:
        os.killpg(pgid, 0)
        return True
    except ProcessLookupError:
        return False
    except PermissionError:
        return True
    except OSError:
        return False


def _run_taskkill(pid: int, *, force: bool) -> bool:
    cmd = ["taskkill", *(["/F"] if force else []), "/T", "/PID", str(pid)]
    try:
        result = subprocess.run(
            cmd,
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
            check=False,
            timeout=5,
        )
        return result.returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def _find_windows_descendants(
    root_pid: int,
    receipt: dict[str, Any] | None,
) -> dict[int, str]:
    """Transitively find birth-time-verified Windows descendants of ``root_pid`` without PID-reuse hazards."""
    if os.name != "nt" or receipt is None:
        return {}
    proc_identity = receipt.get("process_identity")
    if not isinstance(proc_identity, str) or not proc_identity.isdigit():
        return {}
    try:
        table = runtime.process_table()
    except (runtime.OwnershipError, OSError):
        return {}
    root_entry = table.get(root_pid)
    if root_entry is not None and root_entry[1] != proc_identity:
        # Root PID was already recycled by an unrelated process.
        return {}

    owned: dict[int, str] = {root_pid: proc_identity}
    changed = True
    while changed:
        changed = False
        for pid, (parent, identity) in table.items():
            if pid in owned or parent not in owned:
                continue
            try:
                if int(identity) >= int(owned[parent]):
                    owned[pid] = identity
                    changed = True
            except ValueError:
                continue
    return {pid: identity for pid, identity in owned.items() if pid != root_pid}


def _has_exited_without_reap(proc: subprocess.Popen[str]) -> bool:
    """Detect child exit without reaping on POSIX so its PID/session cannot be recycled early."""
    if proc.returncode is not None:
        return True
    if (
        os.name != "nt"
        and hasattr(os, "waitid")
        and hasattr(os, "P_PID")
        and hasattr(os, "WEXITED")
        and hasattr(os, "WNOWAIT")
        and hasattr(os, "WNOHANG")
    ):
        try:
            return os.waitid(os.P_PID, proc.pid, os.WEXITED | os.WNOWAIT | os.WNOHANG) is not None
        except (ChildProcessError, OSError):
            return proc.poll() is not None
    return proc.poll() is not None


def _is_build_server_process(pid: int) -> bool:
    """Return True if ``pid`` is a persistent Roslyn compiler server (VBCSCompiler) on Linux."""
    if not sys.platform.startswith("linux"):
        return False
    try:
        cmdline = Path(f"/proc/{pid}/cmdline").read_bytes()
    except OSError:
        return False
    return b"vbcscompiler" in cmdline.lower()


def _list_posix_group_pids(leader_pid: int, *, ignore_build_servers: bool = False) -> dict[int, str]:
    """Return surviving non-leader ``{pid: birth_identity}`` in ``leader_pid``'s POSIX session or process group."""
    if os.name == "nt":
        return {}
    try:
        table = runtime.process_table()
    except (runtime.OwnershipError, OSError):
        return {}
    matched: dict[int, str] = {}
    for pid, (_parent, birth_identity) in table.items():
        if pid == leader_pid:
            continue
        if ignore_build_servers and _is_build_server_process(pid):
            continue
        try:
            if os.getsid(pid) == leader_pid or os.getpgid(pid) == leader_pid:
                matched[pid] = birth_identity
        except (ProcessLookupError, PermissionError, OSError):
            continue
    return matched


def _signal_posix_pids(leader_pid: int, targets: dict[int, str], sig: int) -> bool:
    """Signal verified POSIX child creations via ``pidfd_open`` + ``pidfd_send_signal`` with safe fallback.

    Returns ``False`` if ``pidfd`` syscalls were unavailable or blocked by the kernel/container (causing
    fallback to identity-checked ``os.kill``), otherwise ``True``.
    """
    pidfd_open = getattr(os, "pidfd_open", None)
    pidfd_send = getattr(signal, "pidfd_send_signal", None)
    pidfd_usable = pidfd_open is not None and pidfd_send is not None
    blocked_errnos = {errno.ENOSYS, errno.EPERM, errno.EACCES, errno.EOPNOTSUPP}
    if hasattr(errno, "ENOTSUP"):
        blocked_errnos.add(errno.ENOTSUP)
    for pid, expected_identity in targets.items():
        if pidfd_usable:
            fd: int | None = None
            try:
                fd = pidfd_open(pid)
                if runtime.process_identity(pid) != expected_identity:
                    continue
                if os.getsid(pid) != leader_pid and os.getpgid(pid) != leader_pid:
                    continue
                pidfd_send(fd, sig)
                continue
            except ProcessLookupError:
                continue
            except OSError as exc:
                if exc.errno in blocked_errnos:
                    pidfd_usable = False
                else:
                    continue
            except runtime.OwnershipError:
                continue
            finally:
                if fd is not None:
                    try:
                        os.close(fd)
                    except OSError:
                        pass
        try:
            if runtime.process_identity(pid) != expected_identity:
                continue
            if os.getsid(pid) != leader_pid and os.getpgid(pid) != leader_pid:
                continue
            os.kill(pid, sig)
        except (ProcessLookupError, PermissionError, OSError, runtime.OwnershipError):
            continue
    return pidfd_usable


def _has_surviving_owned_children(
    proc: subprocess.Popen[str],
    receipt: dict[str, Any] | None,
    *,
    windows_job: _WindowsProcessJob | None = None,
    ignore_build_servers: bool = False,
) -> bool:
    """Return True if any non-leader owned process remains alive in receipt, job object, or OS table."""
    if receipt is not None:
        try:
            if any(pid != proc.pid for pid in runtime.live_processes(receipt)):
                return True
        except (runtime.OwnershipError, OSError):
            pass
    if os.name == "nt":
        if windows_job is not None and windows_job.has_active_processes(exclude_pid=proc.pid):
            return True
        return bool(_find_windows_descendants(proc.pid, receipt))

    return bool(_list_posix_group_pids(proc.pid, ignore_build_servers=ignore_build_servers))


def _terminate_windows_descendants(root_pid: int, receipt: dict[str, Any] | None) -> None:
    for child_pid, child_identity in _find_windows_descendants(root_pid, receipt).items():
        try:
            runtime._terminate_owned(child_pid, child_identity)
        except (runtime.OwnershipError, OSError):
            _run_taskkill(child_pid, force=True)


def _force_kill_owned(
    proc: subprocess.Popen[str],
    *,
    receipt: dict[str, Any] | None = None,
    windows_job: _WindowsProcessJob | None = None,
    own_process_group: bool = True,
    preserve_build_servers: bool = False,
) -> None:
    """Forcefully terminate and reap the full owned process tree."""
    if os.name != "nt":
        if preserve_build_servers and sys.platform.startswith("linux"):
            if proc.poll() is None:
                try:
                    proc.kill()
                except OSError:
                    pass
            remaining = _list_posix_group_pids(proc.pid, ignore_build_servers=True)
            if remaining:
                pidfd_ok = _signal_posix_pids(proc.pid, remaining, signal.SIGKILL)
                if not pidfd_ok and own_process_group and _list_posix_group_pids(proc.pid, ignore_build_servers=True):
                    _signal_posix_group(proc.pid, signal.SIGKILL)
        elif own_process_group:
            if not _signal_posix_group(proc.pid, signal.SIGKILL) and proc.poll() is None:
                try:
                    proc.kill()
                except OSError:
                    pass
        elif proc.poll() is None:
            try:
                proc.kill()
            except OSError:
                pass
    else:
        if windows_job is not None:
            windows_job.terminate()
        if proc.poll() is None:
            _run_taskkill(proc.pid, force=True)
            if proc.poll() is None:
                try:
                    proc.kill()
                except OSError:
                    pass
        _terminate_windows_descendants(proc.pid, receipt)
    try:
        if proc.poll() is None:
            proc.wait(timeout=5)
    except (subprocess.TimeoutExpired, KeyboardInterrupt, OSError):
        pass


def _stop_owned_process(
    proc: subprocess.Popen[str],
    *,
    grace_timeout: float = 5.0,
    receipt: dict[str, Any] | None = None,
    windows_job: _WindowsProcessJob | None = None,
    own_process_group: bool = True,
    preserve_build_servers: bool = False,
) -> None:
    """Terminate and reap the full owned process tree safely, even under repeated interrupts."""
    end = time.monotonic() + max(0.0, grace_timeout)
    if os.name != "nt":
        selective_linux = preserve_build_servers and sys.platform.startswith("linux")
        if selective_linux:
            if proc.poll() is None:
                try:
                    proc.terminate()
                except OSError:
                    pass
            _signal_posix_pids(proc.pid, _list_posix_group_pids(proc.pid, ignore_build_servers=True), signal.SIGTERM)
        elif own_process_group:
            signaled = _signal_posix_group(proc.pid, signal.SIGTERM)
            if not signaled and proc.poll() is None:
                try:
                    proc.terminate()
                except OSError:
                    pass
        elif proc.poll() is None:
            try:
                proc.terminate()
            except OSError:
                pass
        try:
            if proc.poll() is None:
                proc.wait(timeout=max(0.0, end - time.monotonic()))
            if selective_linux:
                while _list_posix_group_pids(proc.pid, ignore_build_servers=True) and time.monotonic() < end:
                    time.sleep(0.05)
            else:
                while own_process_group and _posix_group_alive(proc.pid) and time.monotonic() < end:
                    time.sleep(0.05)
        except (subprocess.TimeoutExpired, KeyboardInterrupt):
            _force_kill_owned(
                proc,
                receipt=receipt,
                windows_job=windows_job,
                own_process_group=own_process_group,
                preserve_build_servers=preserve_build_servers,
            )
            return
        still_alive = (
            bool(_list_posix_group_pids(proc.pid, ignore_build_servers=True))
            if selective_linux
            else (own_process_group and _posix_group_alive(proc.pid))
        )
        if proc.poll() is None or still_alive:
            _force_kill_owned(
                proc,
                receipt=receipt,
                windows_job=windows_job,
                own_process_group=own_process_group,
                preserve_build_servers=preserve_build_servers,
            )
        return

    if proc.poll() is not None:
        _force_kill_owned(proc, receipt=receipt, windows_job=windows_job)
        return

    graceful_tree = _run_taskkill(proc.pid, force=False)
    if not graceful_tree and proc.poll() is None:
        try:
            proc.terminate()
        except OSError:
            pass
    try:
        if proc.poll() is None:
            proc.wait(timeout=max(0.0, end - time.monotonic()))
    except (subprocess.TimeoutExpired, KeyboardInterrupt):
        _force_kill_owned(proc, receipt=receipt, windows_job=windows_job)
        return
    if (
        proc.poll() is None
        or not graceful_tree
        or (windows_job is not None and windows_job.has_active_processes())
        or bool(_find_windows_descendants(proc.pid, receipt))
    ):
        _force_kill_owned(proc, receipt=receipt, windows_job=windows_job)


def _stop_receipt_children(root: Path, receipt: dict[str, Any] | None) -> None:
    """Stop any remaining receipt-tracked children (for example, detached sub-sessions)."""
    if receipt is None or not isinstance(receipt.get("instance"), str):
        return
    try:
        if runtime.live_processes(receipt):
            runtime.stop(root, receipt["instance"])
    except (runtime.OwnershipError, OSError):
        pass
