"""Contract tests for exported sprite assets; no Blender or Unity required."""
import json
import tempfile
import unittest
from pathlib import Path

from PIL import Image

from build_sheet import build_sheet
from make_placeholder import make_placeholder


class SpriteExportTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.source = self.root / "frames"
        self.output = self.root / "export"

    def test_resolution_matrix_preserves_scale_and_unity_rects(self):
        visible_bounds = []
        for size in (96, 128, 192):
            make_placeholder(self.source, size)
            data = build_sheet(self.source, self.output, size=size, columns=2, preview_scale=2)
            with Image.open(self.output / "sheet.png") as sheet:
                self.assertEqual(sheet.size, (2 * size, 2 * size))
                self.assertEqual(sheet.getpixel((0, 0))[3], 0)
                bounds = sheet.crop((0, 0, size, size)).getbbox()
                visible_bounds.append((bounds[2] - bounds[0], bounds[3] - bounds[1]))
            rects = [f["rect_unity_bottom_left"] for f in data["frames"]]
            self.assertEqual([(r["x"], r["y"]) for r in rects],
                             [(0, size), (size, size), (0, 0), (size, 0)])
            self.assertEqual(data["pivot_normalized_bottom_left"], [0.5, 0.125])
            self.assertEqual(data["pixels_per_unit"], 64)
            self.assertEqual(len(data["frames"]), 4)
            self.assertEqual(json.loads((self.output / "animation.json").read_text()), data)
            with Image.open(self.output / "preview.png") as preview:
                self.assertEqual(preview.size, (4 * size, 4 * size))
        self.assertEqual(len(set(visible_bounds)), 1)

    def test_partial_alpha_survives_export_without_outline(self):
        self.source.mkdir()
        frame = Image.new("RGBA", (128, 128))
        frame.putpixel((64, 64), (100, 180, 250, 120))
        frame.save(self.source / "frame.png")
        build_sheet(self.source, self.output, outline=0)
        with Image.open(self.output / "sheet.png") as sheet:
            self.assertEqual(sheet.getpixel((64, 64))[3], 120)
            self.assertEqual(sheet.getpixel((63, 64))[3], 0)

    def test_outline_expands_silhouette_and_uses_shared_palette(self):
        make_placeholder(self.source)
        build_sheet(self.source, self.output, colors=4)
        with Image.open(self.output / "sheet.png") as sheet:
            first = sheet.crop((0, 0, 128, 128))
            second = sheet.crop((128, 0, 256, 128))
            self.assertEqual(first.getpixel((53, 100))[3], 255)
            colors_a = {p for p in first.get_flattened_data() if p[3]}
            colors_b = {p for p in second.get_flattened_data() if p[3]}
            self.assertEqual(colors_a, colors_b)
            self.assertLessEqual(len(colors_a), 5)  # palette plus outline

    def test_rejects_wrong_canvas_and_clipped_outline(self):
        make_placeholder(self.source, 96)
        with self.assertRaisesRegex(ValueError, "expected 128x128"):
            build_sheet(self.source, self.output)
        frame = Image.new("RGBA", (96, 96))
        frame.putpixel((0, 20), (255, 0, 0, 255))
        frame.save(self.source / "idle_0000.png")
        with self.assertRaisesRegex(ValueError, "transparent margin"):
            build_sheet(self.source, self.output, size=96)

    def test_rejects_empty_input_and_invalid_timing(self):
        with self.assertRaisesRegex(ValueError, "No PNG"):
            build_sheet(self.source, self.output)
        for fps in (0, -1, float("nan"), float("inf")):
            with self.assertRaisesRegex(ValueError, "finite and positive"):
                build_sheet(self.source, self.output, fps=fps)


if __name__ == "__main__":
    unittest.main()
