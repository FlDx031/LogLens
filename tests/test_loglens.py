from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]


def run(*args):
    return subprocess.run(
        ["dotnet", "run", "--file", "LogLens.cs", "--", *args],
        cwd=ROOT, capture_output=True, text=True, timeout=120,
    )


class LogLensTests(unittest.TestCase):
    def assert_output(self, args, expected):
        result = run(*args)
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual([line.strip() for line in result.stdout.splitlines()],
                         expected)

    def test_filter(self):
        self.assert_output(
            ["sample.log", "--level", "error", "--top", "3"],
            ["3  Connection timed out", "1  Queue is full"],
        )

    def test_top(self):
        self.assert_output(
            ["sample.log", "--top", "1"], ["3  Connection timed out"],
        )

    def test_no_matches(self):
        self.assert_output(
            ["sample.log", "--level", "DEBUG"], ["No matching log entries."],
        )

    def test_invalid_top(self):
        result = run("sample.log", "--top", "0")
        self.assertEqual(result.returncode, 2)
        self.assertIn("positive integer", result.stderr)

    def test_missing_file(self):
        with tempfile.TemporaryDirectory() as folder:
            result = run(str(Path(folder) / "missing.log"))
            self.assertEqual(result.returncode, 1)
            self.assertIn("Could not read log", result.stderr)

    def test_malformed_lines_ties_and_read_only(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "test.log"
            log = "t|WARN|b\nt|warn|a|x\nt|WARN|b\ninvalid\n\nt||invalid\nt|WARN|a|x\n"
            path.write_text(log, encoding="utf-8")
            original = path.read_bytes()
            result = run(str(path), "--level", "warn")
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertEqual([line.strip() for line in result.stdout.splitlines()],
                             ["2  a|x", "2  b"])
            self.assertIn("Skipped 2 malformed line(s).", result.stderr)
            self.assertEqual(path.read_bytes(), original)


if __name__ == "__main__":
    unittest.main(verbosity=2)
