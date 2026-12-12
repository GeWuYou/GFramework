# Copyright (c) 2025-2026 GeWuYou
# SPDX-License-Identifier: Apache-2.0

"""Ownership and concurrent cleanup tests using only synthetic process records."""
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import Mock, patch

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
        with patch.object(runtime.os, "pidfd_open", return_value=81), patch.object(runtime.os, "close") as close, \
                patch.object(runtime.signal, "pidfd_send_signal") as send:
            runtime._terminate_owned(11, "stale")
            send.assert_not_called()
            runtime._terminate_owned(11, "101")
            send.assert_called_once_with(81, runtime.signal.SIGTERM)
            self.assertEqual(close.call_count, 2)
