"""hrot_lowcar_all.py - U-89: the boarding lab's variant clips baked for EVERY body (the lab tuned them on the PoliceOfficer; the IG plays a man's
own body's copy). Runs hrot_lowcar.py once per (job, body folder) in ONE editor (-ExecutePythonScript), the job's folder swapped.

    HROT_LOWCAR_ALL = {"jobs": [<job json paths, IN ORDER - a later job overwrites an earlier one's clip, as when they were tuned>],
                       "folders": ["/Game/Hrot/People/Anims_USSoldier", ...] (default: every folder with RTG_Car_Enter_mixamo_com),
                       "out": <json: per folder and job, ok / the error>}
"""
import json, os, tempfile, traceback
import unreal

ALL = json.load(open(os.environ["HROT_LOWCAR_ALL"], encoding="utf-8-sig"))
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = open(os.path.join(HERE, "hrot_lowcar.py"), encoding="utf-8").read()
R = {"runs": []}
folders = ALL.get("folders") or sorted({p.rsplit("/", 1)[0] for p in unreal.EditorAssetLibrary.list_assets("/Game/Hrot/People", True, False)
                                        if p.rsplit("/", 1)[1].split(".")[0] == "RTG_Car_Enter_mixamo_com"})
unreal.log_warning(f"[HROT-LOWCAR-ALL] {len(folders)} folders x {len(ALL['jobs'])} jobs")
for folder in folders:
    for jp in ALL["jobs"]:
        job = json.load(open(jp, encoding="utf-8-sig"))
        job["folder"] = folder
        tmp = os.path.join(tempfile.gettempdir(), "hrot_lowcar_all_job.json"); out = os.path.join(tempfile.gettempdir(), "hrot_lowcar_all_out.json")
        job["out"] = out
        json.dump(job, open(tmp, "w", encoding="utf-8"))
        os.environ["HROT_LOWCAR_JOB"] = tmp
        try:
            exec(compile(SRC, "hrot_lowcar.py", "exec"), {"__name__": "hrot_lowcar"})
            r = json.load(open(out, encoding="utf-8"))
            R["runs"].append({"folder": folder, "job": os.path.basename(jp), "ok": r.get("ok"), "clips": sorted(r.get("clips", {})),
                              "why": (r.get("why") or "")[-300:]})
        except Exception:
            R["runs"].append({"folder": folder, "job": os.path.basename(jp), "ok": False, "why": traceback.format_exc()[-300:]})
        unreal.log_warning(f"[HROT-LOWCAR-ALL] {folder} {os.path.basename(jp)}: {R['runs'][-1]['ok']}")
        json.dump(R, open(ALL["out"], "w", encoding="utf-8"), indent=1)
R["done"] = True
json.dump(R, open(ALL["out"], "w", encoding="utf-8"), indent=1)
