"""hrot_wave_graph.py - U-40: the ONE material-graph form of HROT's waves ("hrot-waves/1"), shared by every material that rides the sea
(M_HrotWaterWaves - the water; M_HrotWake - the foam behind a boat or a swimmer). Imported by those builder scripts, never run alone.

    g = Graph(material, mpc)            # node helpers bound to one material and MPC_HrotWaves
    h_cm, slope = wave_sum(g, pxy)      # sum_i Amp_i sin(K_i (Dir_i . P) + Phase_i) and its xy slope, P = world xy (cm)
"""
import math
import unreal

MEL = unreal.MaterialEditingLibrary


class Graph:
    def __init__(self, m, c):
        self.m, self.c = m, c

    def E(self, cls, x, y): return MEL.create_material_expression(self.m, cls, x, y)

    def coll(self, name, x, y):
        e = self.E(unreal.MaterialExpressionCollectionParameter, x, y)
        e.set_editor_property("collection", self.c); e.set_editor_property("parameter_name", name); return e

    def mask(self, src, r, g, b, a, x, y, out=""):
        e = self.E(unreal.MaterialExpressionComponentMask, x, y)
        for k, v in (("r", r), ("g", g), ("b", b), ("a", a)): e.set_editor_property(k, v)
        MEL.connect_material_expressions(src, out, e, ""); return e

    def op(self, cls, a, b, x, y, ao="", bo=""):
        e = self.E(cls, x, y); MEL.connect_material_expressions(a, ao, e, "A"); MEL.connect_material_expressions(b, bo, e, "B"); return e

    def const(self, v, x, y):
        e = self.E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", float(v)); return e


def wave_sum(g, pxy):
    """the three trains of MPC_HrotWaves (written each frame by UHrotDpsWorld::TickWaves from HrotWaves::GpuTrains): height (cm) and slope (xy)"""
    phase = g.coll("Phase", -1800, 600)
    h_sum = gx_sum = None
    for i in range(3):
        y0 = i * 260
        t = g.coll(f"Train{i}", -1800, 200 + y0)
        d = g.mask(t, True, True, False, False, -1600, 200 + y0)
        k = g.mask(t, False, False, True, False, -1600, 260 + y0)
        amp = g.mask(t, False, False, False, True, -1600, 320 + y0)
        dot = g.op(unreal.MaterialExpressionDotProduct, pxy, d, -1400, 200 + y0)
        arg = g.op(unreal.MaterialExpressionAdd, g.op(unreal.MaterialExpressionMultiply, dot, k, -1250, 200 + y0),
                   g.mask(phase, i == 0, i == 1, i == 2, False, -1400, 330 + y0), -1100, 200 + y0)
        s = g.E(unreal.MaterialExpressionSine, -950, 200 + y0); s.set_editor_property("period", 2 * math.pi); MEL.connect_material_expressions(arg, "", s, "")
        co = g.E(unreal.MaterialExpressionCosine, -950, 280 + y0); co.set_editor_property("period", 2 * math.pi); MEL.connect_material_expressions(arg, "", co, "")
        h = g.op(unreal.MaterialExpressionMultiply, s, amp, -800, 200 + y0)
        gr = g.op(unreal.MaterialExpressionMultiply, g.op(unreal.MaterialExpressionMultiply, co, amp, -800, 280 + y0),
                  g.op(unreal.MaterialExpressionMultiply, d, k, -800, 340 + y0), -650, 280 + y0)   # d(h)/d(xy) = A cos(arg) K dir
        h_sum = h if h_sum is None else g.op(unreal.MaterialExpressionAdd, h_sum, h, -500, 200 + y0)
        gx_sum = gr if gx_sum is None else g.op(unreal.MaterialExpressionAdd, gx_sum, gr, -500, 280 + y0)
    return h_sum, gx_sum
