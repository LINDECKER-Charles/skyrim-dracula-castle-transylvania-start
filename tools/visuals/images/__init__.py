"""Image modules: one file per image of docs/images/ (see tools/visuals/README.md, "Image modules").

A module exposes NAME (its file stem), SIZE (w, h), STAMP (bool) and render(assets) -> PIL.Image. Files starting
with "_" are helpers shared by image modules (`from images import _scene`), never rendered on their own.
"""
