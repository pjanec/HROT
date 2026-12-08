# map2d-sandbox — the 2-D map's look in seconds (CE-6515)

Draws ONLY the shared 2-D map layers (`MapInteractionPack.AttachMapLayers`: relief, real-width roads, the terrain plan, contour labels) for a terrain
folder, at fixed windows, to PNGs. No editor, no re-import: the production layers are referenced, never copied. Not in `HROT.sln`, never in a test run.

```bash
dotnet build tools/map2d-sandbox/map2d-sandbox.csproj
# first run imports Štěchovice ONCE into the cache folder (~19 s); later runs load the folder (~8 s) and render each window in ~3-4 s
xvfb-run -a dotnet tools/map2d-sandbox/bin/Debug/net8.0/map2d-sandbox.dll <out-dir> \
  --terrains <cache>/terrain --import assets/terrain-input/Stechovice \
  --crop middle,300,150,160,110,4          # optional 4x crops: window,x,y,w,h,scale
# other terrains: --terrains assets/terrain --name city-battle --window mid,0,0,800,520,2.4   (name,cx,cy,w,h,m-per-px)
```

Default windows are the mockup's three (`docs/designs/map/mockups/map2d-relief.svg`): far 6 m/px, middle 2.4, close 0.6.
