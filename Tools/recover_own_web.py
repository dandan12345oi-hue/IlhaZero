"""Recover the user's own compiled web bundle to a new local folder."""
import argparse, pathlib, zipfile, shutil
p=argparse.ArgumentParser()
p.add_argument('apk');p.add_argument('destination');a=p.parse_args()
dest=pathlib.Path(a.destination).resolve()
if dest.exists():raise SystemExit("Use uma pasta nova, para não sobrescrever arquivos.")
dest.mkdir(parents=True)
with zipfile.ZipFile(a.apk) as z:
    if z.testzip() is not None:raise SystemExit("APK corrompido.")
    prefix='assets/public/'
    for i in z.infolist():
        if not i.filename.startswith(prefix) or i.is_dir():continue
        out=(dest/i.filename[len(prefix):]).resolve()
        if not out.is_relative_to(dest):raise ValueError("Caminho inseguro no ZIP")
        out.parent.mkdir(parents=True,exist_ok=True)
        with z.open(i) as r,out.open('wb') as w:shutil.copyfileobj(r,w)
print("Recuperado bundle compilado. Para teste local: python -m http.server 8080 --directory",dest)
