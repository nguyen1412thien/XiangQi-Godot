"""Capture the native Classic startup and compare unmasked RGB pixels to Web Local."""
from pathlib import Path
from tempfile import TemporaryDirectory
import json
import os
import subprocess

from PIL import Image, ImageChops

verification = Path(__file__).resolve().parent
project = verification.parent
output = verification / "godot-classic"
output.mkdir(exist_ok=True)
engine = os.environ.get("GODOT_PATH", "/Applications/Godot_mono.app/Contents/MacOS/Godot")
viewports = ("1280x720", "1440x900", "390x844", "844x390")


def run(args, log):
    result = subprocess.run([engine, "--path", str(project), *args],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    log.write_text(result.stdout)
    if result.returncode or any(line.startswith(("ERROR:", "WARNING:")) for line in result.stdout.splitlines()):
        raise RuntimeError(f"Godot verification failed. See {log}.")


run(["--headless", "--editor", "--import"], output / "import.log")
run(["--headless", "--quit-after", "2"], output / "headless.log")
run(["--headless", "--script", str(verification / "smoke-local.gd")], output / "local-smoke.log")

results = []
with TemporaryDirectory() as folder:
    for viewport in viewports:
        reference = verification / "web-interactions" / f"{viewport}-local-startup.png"
        frame = Path(folder) / f"{viewport}.png"
        width, height = viewport.split("x")
        script = verification / "capture-godot-frame.gd"
        run(["--resolution", viewport, "--script", str(script), "--", width, height, str(frame)],
            output / f"{viewport}.log")
        native = Image.open(frame).convert("RGB")
        web = Image.open(reference).convert("RGB")
        native.save(output / f"{viewport}.png")
        comparison = Image.new("RGB", (web.width + native.width, max(web.height, native.height)))
        comparison.paste(web, (0, 0))
        comparison.paste(native, (web.width, 0))
        comparison.save(output / f"{viewport}-web-godot.png")

        result = {"viewport": viewport, "web_image": web.size, "godot_image": native.size}
        if native.size == web.size:
            difference = ImageChops.difference(web, native)
            difference.save(output / f"{viewport}-diff.png")
            changed = sum(pixel != (0, 0, 0) for pixel in difference.getdata())
            result.update(changed_pixels=changed, total_pixels=web.width * web.height,
                          changed_percent=round(100 * changed / (web.width * web.height), 4))
            result["status"] = "chưa đạt" if changed else "đạt"
        else:
            result["status"] = "chưa đạt — kích thước ảnh khác nhau"
        results.append(result)

(output / "comparison.json").write_text(json.dumps(results, ensure_ascii=False, indent=2) + "\n")
