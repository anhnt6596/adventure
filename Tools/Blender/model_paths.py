"""Where a model's file goes in the game: the folders of ModelKey.cs, read from it so there is one table."""
import os
import re

PROJECT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
MODELS = os.path.join(PROJECT, "Assets", "_Project", "Resources", "Models")
with open(os.path.join(PROJECT, "Assets", "_Project", "Script", "Art", "ModelKey.cs"), encoding="utf-8") as f:
    FOLDERS = re.findall(r'\{ "(\w*)", "(\w+)" \}', f.read())
if not FOLDERS or FOLDERS[-1][0]:
    raise RuntimeError("ModelKey.cs: no table of folders ending in the \"\" line")


def model_path(file):
    """file: the name with its extension."""
    folder = os.path.join(MODELS, next(d for prefix, d in FOLDERS if file.startswith(prefix)))
    os.makedirs(folder, exist_ok=True)
    return os.path.join(folder, file)
