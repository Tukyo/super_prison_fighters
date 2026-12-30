"""Runs one of the drawing scripts: python Tools/run.py Art/Steam/steam.py main
Everything it makes lands in Tools/Output, which isn't in git."""
import os, shutil, subprocess, sys

TOOLS = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(TOOLS, "Art")
OUTPUT = os.path.join(TOOLS, "Output")

# The pictures and lists the scripts start from
for folder in os.listdir(ART):
    for root, _, files in os.walk(os.path.join(ART, folder)):
        for name in files:
            if not name.endswith((".png", ".txt")):
                continue
            target = os.path.join(OUTPUT, os.path.relpath(root, os.path.join(ART, folder)), name)
            os.makedirs(os.path.dirname(target), exist_ok=True)
            if not os.path.exists(target):
                shutil.copyfile(os.path.join(root, name), target)

# They use each other's drawings
folders = [os.path.join(ART, folder) for folder in os.listdir(ART)]
environment = dict(os.environ, PYTHONPATH=os.pathsep.join(folders), PYTHONDONTWRITEBYTECODE="1")
sys.exit(subprocess.call([sys.executable, os.path.join(TOOLS, sys.argv[1])] + sys.argv[2:], cwd=OUTPUT, env=environment))
