# Renders the icon of the game (sprites/icon.png), which follows a sketch by the user: a gate, a ship
# that comes out of it, and behind them the black hole of the game (ui/black_hole.png). Needs Blender 4.5:
#   blender -b --factory-startup -P tools/make_icon.py -- C:/full/path/icon.png 1024 128 cpu
# With "android" behind that it makes the picture for phones, and with "android mono" the one in one color
# (sprites/android_icon, both 432 wide). The numbers are the size and the samples. Without "cpu" it uses the graphics card, which
# has to compile for many minutes the first time. Render it at 1024 and scale it down to 256.
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__))
out, size, samples = sys.argv[sys.argv.index("--")+1:][:3]
size, samples = int(size), int(samples)
random.seed(11)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
CX, CY, VIEW, CAM = 225, 235, 378, 400.0
# Android cuts a circle of two thirds out of its icon, so there everything has to be closer to the middle.
# "mono" is the outline in white, for phones that give all icons the same color.
ANDROID, MONO = "android" in sys.argv, "mono" in sys.argv
if ANDROID: CX, CY, VIEW = 232, 237, 616
P = lambda x, y: (x-CX, CY-y)

# ---------- materials
def mat(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    return m, m.node_tree.nodes, m.node_tree.links
def metal(name, color, spread=.25, metallic=.55, rough=.42, wear=.5):
    m, n, l = mat(name); b = n["Principled BSDF"]
    geo = n.new("ShaderNodeNewGeometry"); tc = n.new("ShaderNodeTexCoord")
    att = n.new("ShaderNodeAttribute"); att.attribute_name = "tone"
    def noise(scale, detail, stretch=None):
        t = n.new("ShaderNodeTexNoise"); t.inputs["Scale"].default_value = scale; t.inputs["Detail"].default_value = detail
        if stretch:
            mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = stretch
            l.new(tc.outputs["Object"], mp.inputs[0]); l.new(mp.outputs[0], t.inputs["Vector"])
        else: l.new(tc.outputs["Object"], t.inputs["Vector"])
        return t.outputs["Fac"]
    def math_(op, a, c, clamp=False):
        k = n.new("ShaderNodeMath"); k.operation = op; k.use_clamp = clamp
        for i, v in enumerate((a, c)):
            if isinstance(v, (int, float)): k.inputs[i].default_value = v
            else: l.new(v, k.inputs[i])
        return k.outputs[0]
    def ramp(v, a, c):
        r = n.new("ShaderNodeMapRange"); l.new(v, r.inputs[0]); r.inputs[1].default_value = a; r.inputs[2].default_value = c
        return r.outputs[0]
    def mix(f, a, c):
        k = n.new("ShaderNodeMix"); k.data_type = "RGBA"; l.new(f, k.inputs[0])
        for i, v in ((6, a), (7, c)):
            if isinstance(v, tuple): k.inputs[i].default_value = (*v, 1)
            else: l.new(v, k.inputs[i])
        return k.outputs[2]
    tone = mix(att.outputs["Fac"], tuple(c*(1-spread) for c in color), tuple(min(1, c*(1+spread)) for c in color))
    dirt = ramp(noise(.09, 9), .46, .72); streak = ramp(noise(.25, 6, (.18, 1.6, 1)), .5, .78)
    col = mix(math_("MULTIPLY", dirt, .55), tone, tuple(c*.33 for c in color))
    col = mix(math_("MULTIPLY", streak, .45), col, (.05, .045, .04))
    # Bare metal where edges are rubbed off
    bev = n.new("ShaderNodeBevel"); bev.samples = 6; bev.inputs["Radius"].default_value = .55
    dot = n.new("ShaderNodeVectorMath"); dot.operation = "DOT_PRODUCT"
    l.new(bev.outputs[0], dot.inputs[0]); l.new(geo.outputs["Normal"], dot.inputs[1])
    edge = math_("MULTIPLY", ramp(math_("SUBTRACT", 1, dot.outputs["Value"]), .02, .16), ramp(noise(.35, 6), .42, .6))
    edge = math_("MULTIPLY", edge, wear)
    l.new(mix(edge, col, (.72, .74, .78)), b.inputs["Base Color"])
    b.inputs["Metallic"].default_value = metallic
    r = math_("ADD", math_("MULTIPLY", noise(.5, 8), .35), rough-.17, True)
    l.new(math_("ADD", r, math_("MULTIPLY", dirt, .15), True), b.inputs["Roughness"])
    bp = n.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = .18; bp.inputs["Distance"].default_value = .4
    l.new(noise(1.3, 6), bp.inputs["Height"]); l.new(bev.outputs[0], bp.inputs["Normal"]); l.new(bp.outputs[0], b.inputs["Normal"])
    return m
def glow(name, color, power):
    m, n, l = mat(name); b = n["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Emission Color"].default_value = (*color, 1); b.inputs["Emission Strength"].default_value = power
    return m
HULL = metal("hull", (.30, .32, .35)); WING = metal("wing", (.27, .30, .35))
DARK = metal("dark", (.075, .08, .09), metallic=.8, rough=.5, wear=.35)
TRIM = metal("trim", (.46, .47, .50), metallic=.75, rough=.33, wear=.8)
GATE = metal("gate", (.30, .32, .37), metallic=.6, rough=.42, wear=.7)
CLAMP = metal("clamp", (.66, .67, .70), metallic=.5, rough=.36, wear=.6)
BLUE = glow("blue", (.02, .30, 1), 7); GBLUE = glow("gblue", (.02, .07, 1), 5.5)
CORE = glow("core", (.16, .55, 1), 11); WARM = glow("warm", (1, .70, .36), 4); WHITE = glow("white", (.8, .9, 1), 8)

# ---------- mesh helper: gathers solids per material
class Solids:
    def __init__(s): s.v, s.f, s.t = [], [], []
    def prism(s, top, bottom, tone=None):
        i, k = len(s.v), len(top); s.v += top + bottom; tone = random.random() if tone is None else tone
        s.f.append(tuple(range(i, i+k)))
        for j in range(k): s.f.append((i+j, i+k+j, i+k+(j+1) % k, i+(j+1) % k))
        s.t += [tone]*(k+1)
    def box(s, c, ax, ay, az, sx, sy, sz, taper=1):
        c = Vector(c)
        q = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
        s.prism([c+ax*x*sx*taper/2+ay*y*sy*taper/2+az*sz for x, y in q], [c+ax*x*sx/2+ay*y*sy/2 for x, y in q])
    def make(s, name, m, bevel=0, smooth=False):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); me.materials.append(m)
        a = me.attributes.new("tone", "FLOAT", "FACE"); a.data.foreach_set("value", s.t)
        o = bpy.data.objects.new(name, me); sc.collection.objects.link(o)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        if smooth: me.shade_smooth()
        if bevel:
            b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 2; b.limit_method = "ANGLE"; b.angle_limit = .6
        return o

# ---------- the ship: x is right, y is up, and it flies along z
GO = Vector((*P(186, 168), 0))
FAR = 9
# The gate is turned a bit away from the camera, towards where the ship flies
TURN = Vector((0, 0, 1)).rotation_difference(Vector((0.1471, -0.1208, 1))).to_matrix()
GATE_AT = Matrix.Translation((0, 0, CAM*(1-FAR))) @ Matrix.Scale(FAR, 4) @ Matrix.Translation(GO) @ TURN.to_4x4() @ Matrix.Translation(-GO)
hull, wing, dark, trim, warm, blue, core, red = (Solids() for _ in range(8))
def V(x, y, z): return Vector((x, y, z))
def panel(a, b, c, d, out, tgt, small=40, seed=0, detail=.72, thick=1.2, lit=True):
    """Covers a field with four corners with plates, machines and windows."""
    rnd = random.Random(seed); out = Vector(out)
    def at(u, v): return (a*(1-u)+b*u)*(1-v)+(d*(1-u)+c*u)*v
    def go(u0, u1, v0, v1):
        m = at((u0+u1)/2, (v0+v1)/2); du, dv = at(u1, (v0+v1)/2)-at(u0, (v0+v1)/2), at((u0+u1)/2, v1)-at((u0+u1)/2, v0)
        lu, lv = du.length, dv.length
        if lu*lv > small*rnd.uniform(.5, 2.2):
            k = rnd.uniform(.35, .65)
            if lu > lv*rnd.uniform(.8, 1.3): go(u0, u0+(u1-u0)*k, v0, v1); go(u0+(u1-u0)*k, u1, v0, v1)
            else: go(u0, u1, v0, v0+(v1-v0)*k); go(u0, u1, v0+(v1-v0)*k, v1)
            return
        n = du.cross(dv)
        if n.length < 1e-6: return
        n.normalize(); n = n if n.dot(out) > 0 else -n
        def quad(g, h):
            gu, gv = min(g/lu, .45)*(u1-u0), min(g/lv, .45)*(v1-v0)
            return [at(u, v)+n*h for u, v in ((u0+gu, v0+gv), (u1-gu, v0+gv), (u1-gu, v1-gv), (u0+gu, v1-gv))]
        dark.prism(quad(0, -.7), quad(0, -thick-1), .4)
        h = rnd.choice((0, 0, .2, .4, .7, -.3)); tone = rnd.random(); tgt.prism(quad(.17, h), quad(.17, -thick), tone)
        k = rnd.random(); x, y = du.normalized(), dv.normalized(); y = (y-x*y.dot(x)).normalized()
        if k < .4*detail and lu*lv > 14: tgt.prism(quad(rnd.uniform(.8, 1.4), h+.5), quad(.8, h-.1), rnd.random())
        elif k < .75*detail:
            for _ in range(int(lu*lv/4)):
                p = at(u0+(u1-u0)*rnd.uniform(.15, .85), v0+(v1-v0)*rnd.uniform(.15, .85))
                rnd.choice((tgt, dark, dark)).box(p+n*h, x, y, n, min(rnd.uniform(.6, 3), lu*.5), min(rnd.uniform(.5, 1.4), lv*.5), rnd.uniform(.4, 1.3), .85)
        if rnd.random() < .3*detail and lit:
            for j in range(rnd.randint(3, 6)): 
                if (j+1)*.95 < lu*.8: warm.box(m+x*(j*.95-min(lu*.35, 2.4))+n*(h+.5), x, y, n, .5, .36, .3)
    go(0, 1, 0, 1)
def bar(a, b, up, w, h, tgt, step=6, gap=.2):
    """A row of blocks from a to b."""
    a, b, up = Vector(a), Vector(b), Vector(up); L = (b-a).length; d = (b-a)/L; side = d.cross(up).normalized(); up = side.cross(d); k = max(1, round(L/step))
    for i in range(k): tgt.box(a+d*L*(i+.5)/k-up*h/2, d, side, up, L/k-gap, w, h, .9)
def tube(tgt, c, d, r0, r1, L, k=24, tone=.5):
    d = Vector(d).normalized(); x = d.orthogonal().normalized(); y = d.cross(x); c = Vector(c)
    tgt.prism([c+d*L+(x*math.cos(t)+y*math.sin(t))*r1 for t in (math.tau*i/k for i in range(k))],
              [c+(x*math.cos(t)+y*math.sin(t))*r0 for t in (math.tau*i/k for i in range(k))], tone)
def lathe(tgt, o, dx, dy, n, prof, k, gap=0, start=0, turn=math.tau):
    for i in range(k):
        a, b = turn*(i+gap)/k+start, turn*(i+1-gap)/k+start
        tgt.prism([o+(dx*math.cos(a)+dy*math.sin(a))*r+n*h for r, h in prof], [o+(dx*math.cos(b)+dy*math.sin(b))*r+n*h for r, h in prof])
X, Y, Z = V(1, 0, 0), V(0, 1, 0), V(0, 0, 1)
BODY = [(64, 3, 1.4, -1.6), (46, 9, 3.6, -3.6), (20, 15, 6.5, -6), (-10, 20, 9, -8), (-40, 22, 9, -8), (-56, 17, 7, -6)]
ENGINES = []
for s in (1, -1):
    ring = lambda q: [V(s*x, y, q[0]) for x, y in ((0, q[2]), (q[1]*.45, q[2]), (q[1]*.92, q[2]*.3), (q[1], 0), (q[1]*.75, q[3]*.75), (q[1]*.3, q[3]), (0, q[3]))]
    for i, (p, q) in enumerate(zip(BODY, BODY[1:])):
        A, B = ring(p), ring(q)
        for j in range(6):
            m = (A[j]+B[j+1])/2; panel(A[j], B[j], B[j+1], A[j+1], (m.x, m.y*1.5, 0) if j else (0, 1, 0), hull if j < 2 else wing, 26, i*10+j)
        bar(A[2], B[2], Y, .9, .9, trim, 5); bar(A[3]+V(s*.3, 0, 0), B[3]+V(s*.3, 0, 0), Y, 1.6, 2.2, trim, 5); bar(A[1], B[1], Y, .8, .8, trim, 5)
    # Wings, swept back and hanging a little
    le, te, tt, tl = V(s*17, 1, 14), V(s*20, 1, -48), V(s*60, -7, -56), V(s*60, -7, -34); dn = V(0, -3.4, 0); dt = V(0, -1.8, 0)
    panel(le, te, tt, tl, (0, 1, 0), hull, 42, 71, lit=False); panel(le+dn, te+dn, tt+dt, tl+dt, (0, -1, 0), wing, 60, 72, .5, lit=False)
    bar(le+V(0, -1.2, .4), tl+V(0, -.6, .4), Y, 2.6, 3.4, trim, 6); bar(te+V(0, -1.2, 0), tt+V(0, -.6, 0), Y, 1.6, 2.6, dark, 6)
    a, b = le.lerp(te, .42), tl.lerp(tt, .5); bar(a+Y*1.0, b+Y*1.0, Y, 1.8, 1.8, dark, 4)
    # Pods with guns at the tips
    p = V(s*61.5, -7.5, -60); tube(hull, p, Z, 2.6, 3.4, 12, 12); tube(wing, p+Z*12.4, Z, 3.4, 3.4, 16, 12); tube(trim, p+Z*28.8, Z, 3.6, 2.2, 6, 12)
    tube(dark, p+Z*34, Z, 1, .8, 20, 12); tube(trim, p+Z*50, Z, 1.3, 1.3, 4, 12); red.box(p+V(0, 3.2, 15), X, Z, Y, 1.4, 1.4, .9)
    # Engines on the wings, with a lit intake
    p = V(s*31, 3.5, -64); tube(trim, p, Z, 5.4, 7, 6); tube(hull, p+Z*6.4, Z, 7.2, 7.6, 11, 16); tube(wing, p+Z*17.8, Z, 7.6, 7.6, 12, 16); tube(hull, p+Z*30.2, Z, 7.6, 6.8, 9, 16)
    lathe(trim, p+Z*39, X, Y, Z, [(4.6, 0), (6.9, 0), (6.2, 2.6), (5.0, 2.6)], 16, .02); tube(dark, p+Z*38, Z, 4.8, 4.8, 1.4); tube(core, p+Z*39, Z, 1.6, 1.2, 1.2)
    for i in range(10):
        t = math.tau*i/10; d = V(math.cos(t), math.sin(t), 0); dark.box(p+Z*39.4+d*3.2, d, Z.cross(d), Z, 3, .5, .7)
    for i in range(5): dark.box(p+V(0, 7.4, 9+i*5.5), X, Z, Y, 6, 3, 1.1, .8)
    ENGINES.append((p, 5.2)); ENGINES.append((V(s*8, 0, -57), 4)); tube(trim, V(s*8, 0, -57), Z, 4, 5, 5)
    # Big guns beside the bow
    p = V(s*13, 5.5, 12); hull.box(p, X, Z, Y, 6.5, 9, 3.4, .75)
    for k in (-1.3, 1.3): tube(dark, p+V(k, 2.1, 3), Z, .75, .6, 17, 12); tube(trim, p+V(k, 2.1, 18), Z, 1, 1, 2.4, 12)
wing.prism([V(*p, 65.5) for p in ((-2.4, 1), (2.4, 1), (2.4, -1.2), (-2.4, -1.2))], [V(*p, 63.5) for p in ((-3, 1.4), (3, 1.4), (3, -1.6), (-3, -1.6))], .6)
# Blue lines along the bow. The top is flat on purpose, the user wants no bridge or fins there
for s in (1, -1): bar((s*5.4, 7.7, 16), (s*3.4, 3.4, 50), Y, .8, .7, blue, 4, .5)

# It comes out of the gate and flies past the camera on a straight line
PLACE, SCALE, ROLL = V(*P(298, 333), 0), 1.78, math.radians(12)
aim = P(208, 192); gate = Vector((aim[0]*FAR, aim[1]*FAR, CAM*(1-FAR))); f = (PLACE-gate).normalized(); u = (Y-f*Y.dot(f)).normalized(); u = Matrix.Rotation(ROLL, 3, f) @ u; rt = u.cross(f)
M = Matrix.Translation(PLACE) @ Matrix((rt, u, f)).transposed().to_4x4() @ Matrix.Scale(SCALE, 4)
RED = glow("red", (1, .06, .03), 9)
for s, nm, m, b in ((hull, "hull", HULL, .12), (wing, "wing", WING, .12), (dark, "dark", DARK, .08), (trim, "trim", TRIM, .16),
                    (warm, "warm", WARM, 0), (blue, "blue", BLUE, 0), (core, "core", CORE, 0), (red, "red", RED, 0)): s.make(nm, m, b).matrix_world = M

# Flames, and a trail of light behind them that ends in the gate
def flame(name, color, power, fade, soft):
    m, n, l = mat(name); n.remove(n["Principled BSDF"])
    uv, sp, lw = n.new("ShaderNodeAttribute"), n.new("ShaderNodeSeparateXYZ"), n.new("ShaderNodeLayerWeight"); lw.inputs[0].default_value = .5; uv.attribute_name = "along"
    def mth(op, a, b):
        k = n.new("ShaderNodeMath"); k.operation = op
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): k.inputs[i].default_value = v
            else: l.new(v, k.inputs[i])
        return k.outputs[0]
    f = mth("MULTIPLY", mth("POWER", mth("SUBTRACT", 1.001, uv.outputs["Fac"]), fade), mth("POWER", mth("SUBTRACT", 1, lw.outputs["Facing"]), soft))
    em, tr, ad = n.new("ShaderNodeEmission"), n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeAddShader")
    em.inputs[0].default_value = (*color, 1); l.new(mth("MULTIPLY", f, power), em.inputs[1])
    l.new(em.outputs[0], ad.inputs[0]); l.new(tr.outputs[0], ad.inputs[1]); l.new(ad.outputs[0], n["Material Output"].inputs[0]); return m
def cone(p, r0, r1, L, m):
    K, N = 24, 24; v, fc, al = [], [], []
    for j in range(N+1):
        t = j/N; r = r0+(r1-r0)*t
        for i in range(K): v.append((p.x+math.cos(math.tau*i/K)*r, p.y+math.sin(math.tau*i/K)*r, p.z-L*t)); al.append(t)
    for j in range(N):
        for i in range(K): fc.append((j*K+i, j*K+(i+1) % K, (j+1)*K+(i+1) % K, (j+1)*K+i))
    me = bpy.data.meshes.new("cone"); me.from_pydata(v, [], fc); me.materials.append(m); a = me.attributes.new("along", "FLOAT", "POINT"); a.data.foreach_set("value", al)
    me.shade_smooth(); ob = bpy.data.objects.new("cone", me); sc.collection.objects.link(ob); ob.matrix_world = M; ob.visible_shadow = False
HOT, TRAIL = flame("hot", (.2, .5, 1), 9, 1.6, 1.4), flame("trail", (.02, .16, 1), 1.3, 1.5, 2.5)
way = (PLACE-gate).length/SCALE
for p, r in ENGINES: cone(p, r, r*.5, r*9, HOT); cone(p, r*1.15, r*.6, way*.97-60, TRAIL)

# ---------- the gate: same place in the picture, but further away and much bigger
g, gl, cl, gd, wl = Solids(), Solids(), Solids(), Solids(), Solids()
ex, ey, ez = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)); go = GO; R = 100
lathe(g, go, ex, ey, ez, [(R+2.2, -12), (R+5.4, -9), (R+5.4, 1), (R+4.2, 3), (R+2.2, 3)], 72, .025)
lathe(g, go, ex, ey, ez, [(R-5.4, -9), (R-2.2, -12), (R-2.2, 3), (R-4.2, 3), (R-5.4, 1)], 72, .025)
lathe(gd, go, ex, ey, ez, [(R-3, -12), (R+3, -12), (R+3, -.5), (R-3, -.5)], 144)
lathe(gl, go, ex, ey, ez, [(R-1.75, -1), (R+1.75, -1), (R+1.5, 1.4), (R-1.5, 1.4)], 144)
for i in range(180):
    a = math.tau*(i+random.random())/180; d = Vector((math.cos(a), math.sin(a), 0)); t = ez.cross(d); r = R+random.choice((-3.7, 3.7))
    random.choice((g, gd, cl)).box(go+d*r+ez*2.6, t, d, ez, random.uniform(.7, 2.6), random.uniform(.6, 1.5), random.uniform(.5, 1.5), .85)
for i in range(12):
    a = math.tau*i/12; d = Vector((math.cos(a), math.sin(a), 0)); t = ez.cross(d); c = go+d*R
    cl.box(c-ez*13, t, d, ez, 7.4, 13.5, 17.5, .9)
    cl.box(c+ez*4.4, t, d, ez, 4.4, 17.5, 2.6, .82); gd.box(c+ez*6.8, t, d, ez, 2, 9, .9, .9)
    for s in (-1, 1):
        cl.box(c+d*s*8.6-ez*7, t, d, ez, 3.4, 4.4, 9, .75); wl.box(c+d*s*6.6+ez*6.9, t, d, ez, 1.5, 1.5, .7)
for s, nm, m, b in ((g, "g", GATE, .2), (gl, "gl", GBLUE, 0), (cl, "cl", CLAMP, .25), (gd, "gd", DARK, .1), (wl, "wl", WHITE, 0)):
    s.make(nm, m, b).matrix_world = GATE_AT

# The blue of the gate shines: a halo on both sides of the band
for side in (-1, 1):
    K, N = 144, 16; v, fc, al = [], [], []
    for j in range(N+1):
        for i in range(K): d = math.tau*i/K; rr = R+side*20*j/N; v.append((go.x+math.cos(d)*rr, go.y+math.sin(d)*rr, 4.2)); al.append(j/N)
    for j in range(N):
        for i in range(K): fc.append((j*K+i, j*K+(i+1) % K, (j+1)*K+(i+1) % K, (j+1)*K+i))
    me = bpy.data.meshes.new("halo"); me.from_pydata(v, [], fc); a = me.attributes.new("along", "FLOAT", "POINT"); a.data.foreach_set("value", al)
    me.materials.append(flame("halo", (.012, .10, 1), 0.75, 3, 0)); ob = bpy.data.objects.new("halo", me); sc.collection.objects.link(ob)
    ob.matrix_world = GATE_AT; ob.visible_shadow = False

# ---------- the background: the black hole of the game, seen through the gate as if through moving water
N = 2048; FB = 40.0
img = bpy.data.images.load(os.path.join(HERE, "..", "ui", "black_hole.png")); W, H = img.size
bh = np.empty(W*H*4, np.float32); img.pixels.foreach_get(bh); bh = bh.reshape(H, W, 4)[::-1]
bh = np.concatenate((np.where(bh[..., :3] <= .04045, bh[..., :3]/12.92, ((bh[..., :3]+.055)/1.055)**2.4)*bh[..., 3:], bh[..., 3:]), 2)
if ANDROID: fade = np.clip(np.minimum(np.arange(H), np.arange(H)[::-1])/(H*.12), 0, 1).astype(np.float32); bh *= (fade*fade*(3-2*fade))[:, None, None]
rs = np.random.default_rng(5)
HOLE, SHADOW, TILT = (258, 214), 98.0, math.radians(14)     # Place and radius of the shadow, in the sketch
def bilinear(a, x, y):
    h, w = a.shape[:2]; x, y = np.clip(x, 0, w-1.001), np.clip(y, 0, h-1.001); i, j = x.astype(int), y.astype(int); fx, fy = (x-i)[..., None], (y-j)[..., None]
    return (a[j, i]*(1-fx)+a[j, i+1]*fx)*(1-fy)+(a[j+1, i]*(1-fx)+a[j+1, i+1]*fx)*fy
def clouds(x, y, seed):
    g = np.random.default_rng(seed).random((64, 64, 1)).astype(np.float32); g[62:] = g[:2]; g[:, 62:] = g[:, :2]; t = 0
    for k in range(5): t = t+bilinear(g, (x*.012*2**k+7*k) % 62, (y*.012*2**k+3*k) % 62)[..., 0]/2**k
    return t/1.94
# Stars are drawn once, so that the gate can bend them too
star = np.zeros((N, N, 3), np.float32)
for _ in range(round(230*(VIEW/378)**2)):
    x, y = rs.integers(6, N-6, 2); b = rs.random()**9; rad = 1.0+1.9*b; yy, xx = np.mgrid[-6:7, -6:7]
    star[y-6:y+7, x-6:x+7] += (np.exp(-(xx**2+yy**2)/(2*rad**2))*(.7+3*b))[..., None]*np.array([(.7, .82, 1), (1, 1, 1), (1, .85, .66)][rs.integers(3)])
def space(x, y):
    """The light at places of the sketch."""
    dx, dy = x-HOLE[0], y-HOLE[1]; c, s = math.cos(TILT), math.sin(TILT); k = W/2/4.4/SHADOW
    p = bilinear(bh, W/2+(dx*c-dy*s)*k, H/2+(dx*s+dy*c)*k)
    sky = bilinear(star, (x-CX+VIEW/2)/VIEW*N, (y-CY+VIEW/2)/VIEW*N)+np.clip(clouds(x, y, 3)-.42, 0, 1)[..., None]**1.5*np.array((.05, .03, .06))+np.array((.0008, .0009, .0018))
    glow = np.exp(-np.abs(np.hypot(dx, dy)/SHADOW-1.1)*1.1)[..., None]*np.array((.05, .018, .005))
    return p[..., :3]**1.12*1.15+(sky+glow)*(1-p[..., 3:])
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32); xx = (xx+.5)/N*VIEW-VIEW/2+CX; yy = (yy+.5)/N*VIEW-VIEW/2+CY
plate = space(xx, yy)
# Every pixel gets its place on the surface of the tilted gate, and back
Q = np.array(TURN); G = np.array(GO)+Q[:, 2]*-4; EYE = np.array((0, 0, CAM)); RIM = 96.0
def to_gate(x, y):
    d = np.stack((x-CX, CY-y, np.full_like(x, -CAM)), -1); t = Q[:, 2] @ (G-EYE)/(d @ Q[:, 2]); q = (EYE+d*t[..., None]-G) @ Q; return q[..., 0], q[..., 1]
def to_sketch(u, v):
    w = G+u[..., None]*Q[:, 0]+v[..., None]*Q[:, 1]; k = CAM/(CAM-w[..., 2]); return w[..., 0]*k+CX, CY-w[..., 1]*k
def look(a, rr): x, y = to_sketch(np.cos(a)*rr, np.sin(a)*rr); return space(x[:, None], y[:, None])[:, 0]
gu, gv = to_gate(xx, yy); rho = np.hypot(gu, gv)/RIM; ang = np.arctan2(gv, gu); inside = rho < 1
# Only what is inside of the ring is bent, the user wants nothing of it outside
rh, an = rho[inside], ang[inside]
wob = clouds(gu[inside]*2.2+300, gv[inside]*2.2+300, 9)-.5
phase = rh*5.2*math.tau+an*2+wob*2.6                      # Waves that wind themselves into the middle
wave = np.sin(phase); depth = np.clip(rh, 0, 1)**.7*np.clip((1.02-rh)*9, 0, 1)
seen = np.zeros((rh.size, 3), np.float32)
for ch, sp in enumerate((.955, 1, 1.045)):                # Every color bends a bit differently
    seen[:, ch] = look(an-sp*(3.0*(1-rh)**1.5+.03*wave*depth), RIM*(rh*(.74+.60*rh**3)+sp*.115*np.cos(phase)*depth))[:, ch]
crest = np.clip(np.cos(phase+.6), 0, 1)**3*depth
seen = seen*(1+.7*wave*depth)[:, None]+(crest*(.06+.34*rh**2))[:, None]*np.array((.08, .32, 1))+((rh**6)*.6)[:, None]*np.array((.04, .19, 1))+np.array((.001, .006, .022))
plate[inside] = seen
px = np.ones((N, N, 4), np.float32); px[..., :3] = plate[::-1]
im = bpy.data.images.new("plate", N, N, float_buffer=True); im.colorspace_settings.name = "Linear Rec.709"; im.pixels.foreach_set(px.ravel()); im.update()
m, n, l = mat("plate"); n.remove(n["Principled BSDF"]); t = n.new("ShaderNodeTexImage"); t.image = im; em = n.new("ShaderNodeEmission"); l.new(t.outputs[0], em.inputs[0]); l.new(em.outputs[0], n["Material Output"].inputs[0])
h = VIEW/2*FB; me = bpy.data.meshes.new("plate"); me.from_pydata([(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0)], [], [(0, 1, 2, 3)]); me.uv_layers.new().data.foreach_set("uv", (0, 0, 1, 0, 1, 1, 0, 1)); me.materials.append(m)
ob = bpy.data.objects.new("plate", me); ob.location = (0, 0, CAM*(1-FB)); sc.collection.objects.link(ob)
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs[0].default_value = (.004, .004, .006, 1)

# ---------- light and camera
def sun(d, e, c, a):
    L = bpy.data.lights.new("s", "SUN"); L.energy = e; L.color = c; L.angle = a
    o = bpy.data.objects.new("s", L); o.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o); return o
sun((.66, -.68, -.50), 6.2, (1, .95, .88), .009)
# The hot gas behind it all. Only on the gate, because on the ship it made one wing shine and not the other
gas = sun((-.75, .1, .45), 5, (1, .42, .14), .15); only = bpy.data.collections.new("gate"); gas.light_linking.receiver_collection = only
for k in ("g", "cl", "gd"): only.objects.link(bpy.data.objects[k])
sun((-.1, .45, -1), .6, (.6, .75, 1), .5)
# The gate shines on the ship
L = bpy.data.lights.new("gate", "AREA"); L.energy = 5e5; L.color = (.12, .3, 1); L.size = 120
o = bpy.data.objects.new("gate", L); o.location = (-90, 130, 60); o.rotation_euler = (Vector((60, -90, 10))-o.location).to_track_quat("-Z", "Y").to_euler(); sc.collection.objects.link(o)
c = bpy.data.cameras.new("c"); co = bpy.data.objects.new("c", c); co.location = (0, 0, CAM); sc.collection.objects.link(co); sc.camera = co
c.angle = 2*math.atan(VIEW/2/CAM); c.clip_end = 1e5; c.clip_start = 1

# ---------- render
sc.render.engine = "CYCLES"; pr = bpy.context.preferences.addons["cycles"].preferences
CPU = "cpu" in sys.argv
if CPU: sc.render.threads_mode = "FIXED"; sc.render.threads = 8
for kind in () if CPU else ("OPTIX", "CUDA"):
    try:
        pr.compute_device_type = kind; pr.get_devices()
        for d in pr.devices: d.use = d.type == kind
        sc.cycles.device = "GPU"; print("DEVICE", kind); break
    except Exception as e: print(e)
cy = sc.cycles; cy.samples = samples; cy.use_denoising = True; cy.denoiser = "OPENIMAGEDENOISE"; cy.sample_clamp_indirect = 6; cy.filter_width = 1.2
sc.render.resolution_x = sc.render.resolution_y = size; sc.render.resolution_percentage = 100
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = .35
sc.use_nodes = True; nt = sc.node_tree; nt.nodes.clear()
rl = nt.nodes.new("CompositorNodeRLayers"); gn = nt.nodes.new("CompositorNodeGlare"); cp = nt.nodes.new("CompositorNodeComposite")
gn.glare_type = "BLOOM"; gn.quality = "HIGH"
for k, v in (("Threshold", 1.5), ("Strength", .4), ("Size", .45)):
    if k in gn.inputs: gn.inputs[k].default_value = v
nt.links.new(rl.outputs[0], gn.inputs[0]); nt.links.new(gn.outputs[0], cp.inputs[0])
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGB"; sc.render.filepath = out; sc.cycles.transparent_max_bounces = 16
if MONO:
    white = bpy.data.materials.new("mono"); white.use_nodes = True; b = white.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0, 0, 0, 1); b.inputs["Emission Color"].default_value = (1, 1, 1, 1); b.inputs["Emission Strength"].default_value = 1
    for ob in list(sc.objects):
        if ob.type != "MESH": continue
        if ob.name.startswith(("plate", "halo", "cone")): bpy.data.objects.remove(ob)
        else: ob.data.materials.clear(); ob.data.materials.append(white)
    sc.render.film_transparent = True; sc.use_nodes = False; sc.view_settings.view_transform = "Standard"; sc.view_settings.look = "None"; sc.view_settings.exposure = 0
    sc.render.image_settings.color_mode = "RGBA"
bpy.ops.render.render(write_still=True)
