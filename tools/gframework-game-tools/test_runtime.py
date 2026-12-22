# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Ownership and concurrent cleanup tests using only synthetic process records."""
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import Mock, patch, call

from gframework_game_tools import runtime


class RuntimeTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name).resolve()
        self.identities = {11: "101", 12: "102"}
        identity = patch.object(runtime, "process_identity",
                                side_effect=lambda pid, **_: self.identities.get(pid))
        identity.start()
        self.addCleanup(identity.stop)
        processes = patch.object(runtime, "process_table", return_value={})
        self.table = processes.start()
        self.addCleanup(processes.stop)
        process = Mock(pid=11)
        self.data = runtime.started(self.root, process, session_id=11)
        self.instance = self.data["instance"]

    def test_unverified_supervisor_cannot_adopt_processes(self):
        self.table.return_value = {12: (77, "102")}
        data = {**self.data, "supervisor_pid": 77, "session_id": None}
        self.assertEqual(runtime.live_processes(data), {11: "101"})

    def test_surviving_windows_child_cannot_follow_reused_parent_pid(self):
        # Parent PID 11 has a new creation time of 101. The older process still
        # reports 11 as parent, but neither it nor its subtree belongs to us.
        self.table.return_value = {
            11: (1, "101"), 12: (11, "99"), 13: (12, "102"),
            14: (11, "104"), 15: (14, "103"), 16: (14, "105"),
        }
        self.identities.update({12: "99", 13: "102", 14: "104", 15: "103", 16: "105"})
        with patch.object(runtime.sys, "platform", "win32"):
            result = runtime.refresh(self.root, self.data)
            self.assertEqual({entry["pid"] for entry in result["children"]}, {14, 16})
            with patch.object(runtime, "_terminate_owned", side_effect=lambda pid, _: self.identities.pop(pid)):
                runtime.stop(self.root, self.instance)
        self.assertEqual(self.identities, {12: "99", 13: "102", 15: "103"})

    def test_reused_leader_does_not_grant_new_session_ownership(self):
        self.identities[11] = "202"
        self.table.return_value = {11: (1, "202"), 12: (11, "203")}
        with patch.object(runtime.os, "getsid", return_value=11, create=True), \
                patch.object(runtime, "_terminate_owned") as stop:
            self.assertEqual(runtime.status(self.root)["status"], "stopped")
            self.assertEqual(runtime.destroy(self.root, self.instance, False)["status"], "destroyed")
            stop.assert_not_called()

    def test_recorded_child_survives_reused_parent(self):
        self.identities[11] = "202"
        runtime.write_receipt(self.root, {**self.data, "children": [{"pid": 12, "identity": "102"}]})
        with patch.object(runtime, "_terminate_owned", side_effect=lambda pid, _: self.identities.pop(pid)) as stop:
            self.assertEqual(runtime.status(self.root)["status"], "running")
            self.assertEqual(runtime.stop(self.root, self.instance)["status"], "stopped")
            stop.assert_called_once_with(12, "102")

    def test_replacement_during_stop_is_never_signalled(self):
        def replace(_):
            runtime.write_receipt(self.root, {**self.data, "instance": "second", "pid": 12, "process_identity": "102"})

        with patch.object(runtime.time, "sleep", side_effect=replace), patch.object(runtime, "_terminate_owned") as stop:
            with self.assertRaises(runtime.OwnershipError):
                runtime.stop(self.root, self.instance)
            stop.assert_called_once_with(11, "101")
            self.assertEqual(runtime.read_receipt(self.root)["instance"], "second")

    def test_concurrent_destroy_is_terminal(self):
        def destroy(_):
            self.identities.clear()
            runtime.write_receipt(self.root, {**self.data, "status": "destroyed", "resources_created": False})

        with patch.object(runtime.time, "sleep", side_effect=destroy), patch.object(runtime, "_terminate_owned"):
            self.assertEqual(runtime.stop(self.root, self.instance)["status"], "destroyed")
            self.assertFalse(runtime.read_receipt(self.root)["resources_created"])

    @unittest.skipUnless(hasattr(os, "pidfd_open"), "Linux pidfd")
    def test_linux_pins_before_validation(self):
        with patch.object(runtime.os, "pidfd_open", return_value=81) as opening, patch.object(runtime.os, "close") as close, \
                patch.object(runtime.signal, "pidfd_send_signal") as send:
            order = Mock()
            order.attach_mock(opening, "open")
            order.attach_mock(runtime.process_identity, "verify")
            order.attach_mock(send, "send")
            runtime._terminate_owned(11, "stale")
            send.assert_not_called()
            order.reset_mock()
            runtime._terminate_owned(11, "101")
            self.assertEqual(order.mock_calls, [call.open(11), call.verify(11), call.send(81, runtime.signal.SIGTERM)])
            send.assert_called_once_with(81, runtime.signal.SIGTERM)
            self.assertEqual(close.call_count, 2)

    def test_proc_stat_name_can_contain_invalid_utf8_and_parentheses(self):
        path = self.root / "stat"
        path.write_bytes(b"12 (a)\xff (x)\n) S 11 " + b"0 " * 17 + b"102 0\n")
        self.assertEqual(runtime._linux_stat(path), (b"S", 11, "102"))
        path.write_bytes(b"12 (bad) S")
        with self.assertRaises(ValueError):
            runtime._linux_stat(path)

    def test_subreaper_requires_verified_supervisor(self):
        with patch.object(runtime, "_subreaper_pid", os.getpid()):
            self.identities[os.getpid()] = "98"
            with self.assertRaises(runtime.OwnershipError):
                runtime.started(self.root, Mock(pid=42))
            self.identities.pop(11)
            self.identities[42] = "104"
            receipt = runtime.started(self.root, Mock(pid=42), supervisor_pid=os.getpid(), supervisor_identity="98")
            self.identities.pop(42)
            self.identities[44] = "107"
            self.table.return_value = {os.getpid(): (1, "98"), 44: (os.getpid(), "107")}
            self.assertEqual(runtime.status(self.root)["status"], "running")
            self.assertEqual(runtime.refresh(self.root, receipt)["children"], [{"pid": 44, "identity": "107"}])

    def test_task_identity_validation_and_standalone_fallback(self):
        with patch.dict(os.environ, {}, clear=True):
            self.assertEqual(runtime.task_identity(), "standalone")
            with self.assertRaises(runtime.OwnershipError):
                runtime.task_identity(require_explicit=True)
        for bad in ("", "   ", " task-a", "task-a ", "\ttask-a"):
            with self.subTest(bad=bad), patch.dict(os.environ, {"PREVIEW_TASK_ID": bad}):
                with self.assertRaises(runtime.OwnershipError):
                    runtime.task_identity()
                with self.assertRaises(runtime.OwnershipError):
                    runtime.task_identity(require_explicit=True)
        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "standalone"}):
            self.assertEqual(runtime.task_identity(), "standalone")
            with self.assertRaises(runtime.OwnershipError):
                runtime.task_identity(require_explicit=True)
        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "task-valid"}):
            self.assertEqual(runtime.task_identity(require_explicit=True), "task-valid")

    def test_bind_rejects_mismatched_and_standalone_callers(self):
        bound_root = self.root / "managed"
        bound_root.mkdir()
        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "task-a"}):
            first = runtime.bind(bound_root)
            self.assertEqual(first["status"], "bound")
            self.assertFalse(first["resources_created"])
            self.assertEqual(first["task"], "task-a")
            self.assertEqual(runtime.bind(bound_root), first)
            self.assertEqual(runtime.status(bound_root), first)

        with patch.dict(os.environ, {}, clear=True):
            for call_fn in (
                lambda: runtime.status(bound_root),
                lambda: runtime.started(bound_root, Mock(pid=11)),
                lambda: runtime.stop(bound_root, first["instance"]),
                lambda: runtime.destroy(bound_root, first["instance"], False),
            ):
                with self.assertRaisesRegex(runtime.OwnershipError, "task-a.*standalone"):
                    call_fn()
            with self.assertRaisesRegex(runtime.OwnershipError, "PREVIEW_TASK_ID is required"):
                runtime.bind(bound_root)

        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "task-b"}):
            with self.assertRaisesRegex(runtime.OwnershipError, "recorded='task-a'.*current='task-b'"):
                runtime.status(bound_root)
            with self.assertRaisesRegex(runtime.OwnershipError, "recorded='task-a'.*current='task-b'"):
                runtime.bind(bound_root)

    def test_bind_lifecycle_with_and_without_process_launch(self):
        # Case 1: bind -> started -> stop -> destroy -> re-bind by next task
        managed = self.root / "with-proc"
        managed.mkdir()
        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "task-a"}):
            bound = runtime.bind(managed)
            self.assertEqual(bound["status"], "bound")
            launched = runtime.started(managed, Mock(pid=11), session_id=11)
            self.assertEqual(launched["status"], "running")
            self.assertEqual(runtime.bind(managed)["status"], "running")
            with patch.object(runtime, "_terminate_owned", side_effect=lambda pid, _: self.identities.pop(pid)):
                stopped = runtime.stop(managed, launched["instance"])
                self.assertEqual(stopped["status"], "stopped")
            destroyed = runtime.destroy(managed, launched["instance"], False)
            self.assertEqual(destroyed["status"], "destroyed")
            self.assertFalse(destroyed["resources_created"])
            rebound_same = runtime.bind(managed)
            self.assertEqual(rebound_same["status"], "bound")
            self.assertNotEqual(rebound_same["instance"], destroyed["instance"])
            runtime.destroy(managed, rebound_same["instance"], False)

        # Case 2: bind -> dry-run -> no-op stop preserves bound -> destroy -> re-bind by next task
        idle = self.root / "no-proc"
        idle.mkdir()
        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "task-a"}):
            bound = runtime.bind(idle)
            self.assertEqual(runtime.stop(idle, bound["instance"], dry_run=True)["status"], "planned")
            self.assertEqual(runtime.stop(idle, bound["instance"], destroy=False)["status"], "bound")
            destroyed = runtime.destroy(idle, bound["instance"], False)
            self.assertEqual(destroyed["status"], "destroyed")
            self.assertFalse(destroyed["resources_created"])
        with patch.dict(os.environ, {"PREVIEW_TASK_ID": "task-b"}):
            rebound = runtime.bind(idle)
            self.assertEqual(rebound["status"], "bound")
            self.assertEqual(rebound["task"], "task-b")
