# download Commons files by title into a directory, as WAV (decoded by ffmpeg), with a licence list
import sys, json, time, urllib.request, urllib.parse, os, subprocess
UA={"User-Agent":"sound-research-script/1.0 (generic client)"}
def get(url): return urllib.request.urlopen(urllib.request.Request(url,headers=UA),timeout=60).read()
out=sys.argv[1]; lic=[]
for t in sys.argv[2:]:
    for attempt in range(4):
        try:
            q=json.loads(get("https://commons.wikimedia.org/w/api.php?action=query&prop=imageinfo&iiprop=url|extmetadata&format=json&titles="+urllib.parse.quote(t)))
            ii=list(q["query"]["pages"].values())[0]["imageinfo"][0]; url=ii["url"]; L=ii["extmetadata"].get("LicenseShortName",{}).get("value","?")
            a=ii["extmetadata"].get("Artist",{}).get("value","?")
            raw=os.path.join(out,"raw_"+os.path.basename(urllib.parse.urlparse(url).path)); open(raw,"wb").write(get(url))
            wav=os.path.join(out,os.path.splitext(os.path.basename(raw))[0][4:]+".wav")
            subprocess.run(["ffmpeg","-y","-loglevel","error","-i",raw,"-ac","1","-ar","48000",wav],check=True)
            lic.append({"title":t,"url":url,"licence":L,"artist":a}); print("ok",L,os.path.basename(wav)); break
        except Exception as e:
            print("retry",t,e); time.sleep(5*(attempt+1))
    time.sleep(2)
json.dump(lic,open(os.path.join(out,"licences.json"),"w"),indent=1)
