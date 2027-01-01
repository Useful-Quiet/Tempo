"""Offline reservation checks; never contact GitHub or create tags."""
import importlib.util, pathlib, unittest
from unittest.mock import patch
import release_common as c
spec = importlib.util.spec_from_file_location("reservation", pathlib.Path(__file__).with_name("reserve-tag.py"))
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
SHA = "a" * 40
class Checks(unittest.TestCase):
    def test_reserve_absent_tag(self):
        with patch.object(r,"api",return_value={"object":{"sha":SHA}}), patch.object(r,"optional",return_value=None), patch.object(r,"source_tag") as verify, patch.object(r,"gh") as post:
            r.reserve("repos/test","0.2.6",SHA)
            post.assert_called_once()
            verify.assert_called_once_with("repos/test","0.2.6",SHA)
    def test_existing_matching_tag(self):
        with patch.object(r,"api",return_value={"object":{"sha":SHA}}), patch.object(r,"optional",side_effect=[None,{"exists":True}]), patch.object(r,"source_tag"), patch.object(r,"gh") as post:
            r.reserve("repos/test","0.2.6",SHA)
            post.assert_not_called()
    def test_main_moved(self):
        with patch.object(r,"api",return_value={"object":{"sha":"b"*40}}), patch.object(r,"gh") as post:
            with self.assertRaises(RuntimeError): r.reserve("repos/test","0.2.6",SHA)
            post.assert_not_called()
    def test_conflicting_tag(self):
        with patch.object(r,"api",return_value={"object":{"sha":SHA}}), patch.object(r,"optional",side_effect=[None,{"exists":True}]), patch.object(r,"source_tag",side_effect=RuntimeError("mismatch")), patch.object(r,"gh") as post:
            with self.assertRaises(RuntimeError): r.reserve("repos/test","0.2.6",SHA)
            post.assert_not_called()
    def test_released_version(self):
        with patch.object(r,"api",return_value={"object":{"sha":SHA}}), patch.object(r,"optional",return_value={"exists":True}), patch.object(r,"gh") as post:
            with self.assertRaises(RuntimeError): r.reserve("repos/test","0.2.6",SHA)
            post.assert_not_called()
    def test_tag_direct_source(self):
        for kind,sha in (("tag",SHA),("commit","b"*40)):
            with patch.object(c,"api",return_value={"ref":"refs/tags/v0.2.6","object":{"type":kind,"sha":sha}}):
                with self.assertRaises(RuntimeError): c.source_tag("repos/test","0.2.6",SHA)
    def test_lookup_errors_closed(self):
        import subprocess
        for code,out in ((1,"HTTP/2.0 403 Forbidden"),(1,"HTTP/2.0 500 Error"),(1,""),(0,"HTTP/2.0 404 Not Found")):
            with patch.object(c.subprocess,"run",return_value=subprocess.CompletedProcess([],code,out,"")):
                with self.assertRaises(RuntimeError): c.optional("anything")
    def test_explicit_404(self):
        import subprocess
        with patch.object(c.subprocess,"run",return_value=subprocess.CompletedProcess([],1,"HTTP/2.0 404 Not Found","")):
            self.assertIsNone(c.optional("anything"))
    def test_repository_identity(self):
        for repo in ("Useful-Quiet/Tempo", "dlee0864/Tempo"):
            with patch.object(c,"api",return_value={"id":1495896171,"full_name":repo,"default_branch":"main"}):
                self.assertEqual(c.identity(repo),"repos/"+repo)
        for data in ({"id":1,"full_name":"Useful-Quiet/Tempo","default_branch":"main"},{"id":1495896171,"full_name":"someone/Tempo","default_branch":"main"},{"id":1495896171,"full_name":"Useful-Quiet/Tempo","default_branch":"dev"}):
            with patch.object(c,"api",return_value=data):
                with self.assertRaises(RuntimeError): c.identity("Useful-Quiet/Tempo")
        with patch.object(c,"api") as api:
            with self.assertRaises(RuntimeError): c.identity("someone/Tempo")
            api.assert_not_called()
    def test_invalid_version_or_sha(self):
        for version, sha in (("v0.2.6",SHA),("0.2.6","bad")):
            with patch.object(r,"gh") as post:
                with self.assertRaises(RuntimeError): r.reserve("repos/test",version,sha)
                post.assert_not_called()
    def test_head_moves_before_create(self):
        with patch.object(r,"api",side_effect=[{"object":{"sha":SHA}},{"object":{"sha":"b"*40}}]), patch.object(r,"optional",return_value=None), patch.object(r,"gh") as post:
            with self.assertRaises(RuntimeError): r.reserve("repos/test","0.2.6",SHA)
            post.assert_not_called()

    def test_versioned_candidate_name(self):
        self.assertEqual(c.candidate_package_name("0.6.0"), "Tempo-0.6.0-release-package")
        c.require_package_artifact_name({"name":"Tempo-0.6.0-release-package"}, "0.6.0")
    def test_candidate_name_rejects_wrong_kind_version_or_legacy(self):
        for name in ("Tempo-0.5.0-release-package", "Tempo-release-package", "Tempo-0.6.0-Windows", "Cubby-0.6.0-release-package"):
            with self.assertRaises(RuntimeError): c.require_package_artifact_name({"name":name}, "0.6.0")
    def test_candidate_name_rejects_invalid_version(self):
        for version in ("v0.6.0", "0.6", "../0.6.0"):
            with self.assertRaises(RuntimeError): c.candidate_package_name(version)

    def test_version_display_has_no_stale_literals(self):
        root = pathlib.Path(__file__).resolve().parent.parent
        for path in root.glob("*.cs"):
            self.assertNotRegex(path.read_text(encoding="utf-8-sig"), r'"(?:Version\s+|Tempo\s+)\d+\.\d+\.\d+', path.name)
        tempo = (root / "Tempo.cs").read_text(encoding="utf-8-sig")
        manager = (root / "WidgetManager.cs").read_text(encoding="utf-8-sig")
        installer = (root / "Installer.cs").read_text(encoding="utf-8-sig")
        self.assertIn("t.Txt(g,AppVersion.SettingsLabel", tempo)
        self.assertIn("new ToolStripMenuItem(AppVersion.MenuLabel)", tempo)
        self.assertIn("Text=AppVersion.TrayLabel", manager)
        self.assertIn('k.SetValue("DisplayVersion",AppVersion.Number)', installer)

if __name__ == "__main__":
    unittest.main()
