import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
import betterblox as app


class LinuxTests(unittest.TestCase):
    def test_detection(self):
        with patch("shutil.which", return_value=None):
            self.assertEqual(app.available(), "Flatpak required")
        with patch("shutil.which", return_value="flatpak"), patch("subprocess.run") as run:
            run.return_value.returncode = 1
            self.assertEqual(app.available(), "Sober required")
            run.return_value.returncode = 0
            self.assertEqual(app.available(), "Ready")
            run.assert_called_with(["flatpak", "info", "org.vinegarhq.Sober"], capture_output=True)

    def test_actions(self):
        with patch("subprocess.Popen") as popen:
            app.start()
            popen.assert_called_with(["flatpak", "run", "org.vinegarhq.Sober"], start_new_session=True)
            app.start(True)
            popen.assert_called_with(["flatpak", "run", "org.vinegarhq.Sober", "config"], start_new_session=True)

    def test_settings(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(app, "CONFIG", Path(tmp) / "settings.json"):
            self.assertEqual(app.preferences(), {})
            app.save("Mint", True)
            self.assertEqual(app.preferences(), {"accent": "Mint", "close": True})
            app.CONFIG.write_text("{")
            self.assertEqual(app.preferences(), {})

    def test_shortcut(self):
        with tempfile.TemporaryDirectory() as tmp, patch.dict("os.environ", {"XDG_DATA_HOME": tmp}):
            with patch.object(app, "ROOT", Path(tmp) / "Game 100%"):
                app.install_shortcut()
                entry = (Path(tmp) / "applications/betterblox.desktop").read_text()
                self.assertIn('Game 100%%', entry)
                self.assertIn('Exec=python3 "', entry)


if __name__ == "__main__":
    unittest.main()
