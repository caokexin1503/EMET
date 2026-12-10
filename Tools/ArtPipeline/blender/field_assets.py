# [E]MET Field3D — modular low-poly assets for the 3D wheat-field section (style B "pixel golden hour").
#
# Rebuilds every asset procedurally from the style test (ArtSource/work/3D_Style/scripts/build_scene.py),
# one object per asset, origin at the base centre, transforms applied, triangulated, flat-shaded,
# with vertex colours (sRGB, EMET24) + simple UVs, and exports one FBX per asset for Unity.
#
#   blender -b --factory-startup --python Tools/ArtPipeline/blender/field_assets.py
#
# Output: Assets/Art/Models/Field/*.fbx, ArtSource/blender/Field_Assets.blend (local, not committed),
#         and a tri-count table on stdout.
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Euler

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT_FBX = os.path.join(ROOT, "Assets", "Art", "Models", "Field")
OUT_BLEND = os.path.join(ROOT, "ArtSource", "blender", "Field_Assets.blend")

# ---------- reset ----------
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.unit_settings.system = "METRIC"
sc.unit_settings.scale_length = 1.0


# ---------- EMET24 colours (sRGB hex) ----------
def hexrgb(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def lin(c):
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


EMET = {  # only the entries used here
    "Void": "07060d", "SpaceBlue": "262b4a", "DarkWood": "2a1b17", "Wood": "4d2f24", "WarmWood": "7a4a32",
    "Amber": "b07848", "LampGold": "e3b46a", "SkinShadow": "8a5a4a", "WheatDark": "8f7a3a", "Wheat": "d8c27a",
    "Concrete": "5b5d63", "Dust": "9a9a96",
}

MATS = {}


def mat(name, emet):
    """Flat material: one base colour from EMET24. Vertex colours carry the same colour (or a gradient)."""
    m = bpy.data.materials.new(name)
    rgb = hexrgb(EMET[emet])
    m.diffuse_color = (*lin(rgb), 1)
    bs = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (*lin(rgb), 1)
    bs.inputs["Roughness"].default_value = 1.0
    bs.inputs["Metallic"].default_value = 0.0
    m["emet24"] = EMET[emet]
    m["srgb"] = rgb
    MATS[name] = m
    return m


M_WHEAT = mat("Field_Wheat", "Wheat")             # vertex colour: WheatDark at the root -> Wheat -> LampGold head
M_GROUND = mat("Field_Ground", "WheatDark")
M_DIRT = mat("Field_RoadDirt", "Dust")
M_RUT = mat("Field_RoadRut", "SkinShadow")
M_VERGE = mat("Field_RoadVerge", "WheatDark")
M_CONC = mat("Field_Concrete", "Dust")
M_CONC_D = mat("Field_ConcreteDark", "Concrete")
M_POLE = mat("Field_PoleWood", "Wood")
M_WIRE = mat("Field_Wire", "DarkWood")
M_RUST = mat("Field_Rust", "WarmWood")
M_TYRE = mat("Field_Tyre", "DarkWood")
M_GLASS = mat("Field_CarWindow", "SpaceBlue")
M_REBAR = mat("Field_Rebar", "Amber")


# ---------- helpers ----------
class Builder:
    """Collects geometry in one bmesh with a material list; faces get a material index."""

    def __init__(self, mats):
        self.bm = bmesh.new()
        self.mats = list(mats)

    def mi(self, m):
        return self.mats.index(m)

    def box(self, center, size, m, rot=None, taper_top=None):
        mtx = Matrix.Translation(Vector(center))
        if rot:
            mtx = mtx @ Euler(rot).to_matrix().to_4x4()
        mtx = mtx @ Matrix.Diagonal((size[0], size[1], size[2], 1))
        ret = bmesh.ops.create_cube(self.bm, size=1.0, matrix=mtx)
        vs = ret["verts"]
        if taper_top:  # scale the top ring in X/Y around the box centre axis
            c = Vector(center)
            for v in vs:
                if v.co.z > c.z:
                    v.co.x = c.x + (v.co.x - c.x) * taper_top[0]
                    v.co.y = c.y + (v.co.y - c.y) * taper_top[1]
        self._mat(vs, m)
        return vs

    def cyl(self, mtx, r1, r2, depth, segs, m, caps=True):
        ret = bmesh.ops.create_cone(self.bm, cap_ends=caps, segments=segs, radius1=r1, radius2=r2, depth=depth,
                                    matrix=mtx)
        self._mat(ret["verts"], m)
        return ret["verts"]

    def rock(self, center, radius, jitter, rr, m, squash=(1, 1, 1)):
        ret = bmesh.ops.create_icosphere(self.bm, subdivisions=2, radius=radius,
                                         matrix=Matrix.Translation(Vector(center)))
        for v in ret["verts"]:
            off = v.co - Vector(center)
            off *= rr.uniform(1 - jitter, 1 + jitter)
            v.co = Vector(center) + Vector((off.x * squash[0], off.y * squash[1], off.z * squash[2]))
        self._mat(ret["verts"], m)
        return ret["verts"]

    def _mat(self, verts, m):
        vs = set(verts)
        idx = self.mi(m)
        for f in self.bm.faces:
            if all(v in vs for v in f.verts):
                f.material_index = idx


def finish(name, b, origin="base", uv="box", vcol=None, smooth=False):
    """bmesh -> triangulated, flat-shaded mesh object, origin at base centre (or bbox centre)."""
    bm = b.bm
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    # re-origin
    xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]; zs = [v.co.z for v in bm.verts]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    cz = min(zs) if origin == "base" else (min(zs) + max(zs)) / 2
    if origin == "keep":
        cx = cy = cz = 0.0
    for v in bm.verts:
        v.co -= Vector((cx, cy, cz))
    for f in bm.faces:
        f.smooth = smooth
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in b.mats:
        me.materials.append(m)
    # UVs: box projection, 1 UV unit = 1 m (flat materials ignore them; there for later detail textures)
    if uv == "box":
        uvl = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            n = poly.normal
            ax = max(range(3), key=lambda i: abs(n[i]))
            for li in poly.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                uvl.data[li].uv = (co.y, co.z) if ax == 0 else (co.x, co.z) if ax == 1 else (co.x, co.y)
    elif callable(uv):
        uvl = me.uv_layers.new(name="UVMap")
        uv(me, uvl)
    # vertex colours (sRGB bytes) = material colour, or a custom per-corner function
    ca = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for poly in me.polygons:
        base = me.materials[poly.material_index]["srgb"]
        for li in poly.loop_indices:
            c = vcol(me, poly, li) if vcol else base
            ca.data[li].color_srgb = (*c, 1.0)
    me.color_attributes.active_color = ca
    me.validate()
    o = bpy.data.objects.new(name, me)
    return o


ASSETS = []  # (fbx name, [objects])


def asset(fbx_name, *objs):
    coll = bpy.data.collections.new(fbx_name)
    sc.collection.children.link(coll)
    for o in objs:
        coll.objects.link(o)
    ASSETS.append((fbx_name, list(objs)))


# ---------- 1. Wheat clumps (LOD0 + LOD1) ----------
def wheat_clump(name, n, seed, height, lod):
    rr = random.Random(seed)
    b = Builder([M_WHEAT])
    bm = b.bm
    info = {}  # vert -> (stalk rand, height01, is_head)
    stalks = []
    for i in range(n):
        stalks.append(dict(ox=rr.uniform(-0.18, 0.18), oy=rr.uniform(-0.18, 0.18), h=height * rr.uniform(0.85, 1.12),
                           lean=Vector((rr.uniform(-0.12, 0.12), rr.uniform(-0.12, 0.12), 0)),
                           j=Vector((rr.uniform(-.2, .2), rr.uniform(-.2, .2), 0)), rot=rr.uniform(0, math.pi),
                           r=rr.random()))
    if lod == 1:
        stalks = stalks[::2]  # the same stalks LOD0 has, every other one, so the switch doesn't pop
    for s in stalks:
        h, lean = s["h"], s["lean"]
        base = Vector((s["ox"], s["oy"], 0))
        top = base + Vector((0, 0, h * 0.78)) + lean * h
        if lod == 0:  # stem: open 3-sided prism, tapering (6 tris)
            r0, r1 = 0.012, 0.006
            ring0 = [bm.verts.new(base + Vector((math.cos(a) * r0, math.sin(a) * r0, 0))) for a in (0, 2.09, 4.19)]
            ring1 = [bm.verts.new(top + Vector((math.cos(a) * r1, math.sin(a) * r1, 0))) for a in (0, 2.09, 4.19)]
            for k in range(3):
                bm.faces.new((ring0[k], ring0[(k + 1) % 3], ring1[(k + 1) % 3], ring1[k]))
        else:  # stem: one thin quad (2 tris), random facing
            d = Vector((math.cos(s["rot"]), math.sin(s["rot"]), 0)) * 0.016
            ring0 = [bm.verts.new(base - d), bm.verts.new(base + d)]
            ring1 = [bm.verts.new(top + d * 0.5), bm.verts.new(top - d * 0.5)]
            bm.faces.new((ring0[0], ring0[1], ring1[0], ring1[1]))
        for v in ring0:
            info[v] = (s["r"], 0.0, 0)
        for v in ring1:
            info[v] = (s["r"], 0.78, 0)
        # head: elongated diamond (LOD0: 3-ring, 6 tris; LOD1: 2-ring, 4 tris)
        dirn = (Vector((0, 0, 1)) + lean * 1.6 + s["j"]).normalized()
        hl = h * 0.22
        mid = top + dirn * hl * 0.45
        tip = top + dirn * hl
        side = dirn.cross(Vector((1, 0, 0))).normalized()
        side2 = dirn.cross(side).normalized()
        w = 0.03 if lod == 0 else 0.036
        angs = (0, 2.09, 4.19) if lod == 0 else (s["rot"], s["rot"] + math.pi)
        ring = [bm.verts.new(mid + (side * math.cos(a) + side2 * math.sin(a)) * w) for a in angs]
        vt0 = bm.verts.new(top)
        vt1 = bm.verts.new(tip)
        k_n = len(ring)
        if lod == 0:
            for k in range(3):
                bm.faces.new((vt0, ring[(k + 1) % 3], ring[k]))
                bm.faces.new((ring[k], ring[(k + 1) % 3], vt1))
        else:  # flat diamond, one face: the wheat shader draws Cull Off (LOD1 stems are single quads too)
            bm.faces.new((vt0, ring[0], vt1, ring[1]))
        for v in ring:
            info[v] = (s["r"], 0.9, 1)
        info[vt0] = (s["r"], 0.8, 1)
        info[vt1] = (s["r"], 1.0, 1)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    vinfo = [info[v] for v in bm.verts]  # vertex order is preserved by to_mesh (no remove_doubles for wheat)

    cd, cw, cg = hexrgb(EMET["WheatDark"]), hexrgb(EMET["Wheat"]), hexrgb(EMET["LampGold"])

    def vcol(me, poly, li):
        r, t, head = vinfo[me.loops[li].vertex_index]
        if head:
            return cg
        k = min(1.0, t / 0.6)  # root WheatDark -> Wheat by 60 % of the stem
        return tuple(a + (bb - a) * k for a, bb in zip(cd, cw))

    def uvf(me, uvl):  # U = per-stalk random (for per-stalk sway phase), V = height 0..1 (sway weight)
        for li, lp in enumerate(me.loops):
            r, t, _ = vinfo[lp.vertex_index]
            uvl.data[li].uv = (r, t)

    # build mesh without remove_doubles (keeps vinfo order)
    xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    for v in bm.verts:
        v.co -= Vector((cx, cy, 0))
    for f in bm.faces:
        f.smooth = False
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(M_WHEAT)
    uvl = me.uv_layers.new(name="UVMap")
    uvf(me, uvl)
    ca = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for poly in me.polygons:
        for li in poly.loop_indices:
            ca.data[li].color_srgb = (*vcol(me, poly, li), 1.0)
    me.validate()
    return bpy.data.objects.new(name, me)


for key, (n, seed, h) in zip("ABC", ((9, 100, 1.0), (11, 101, 1.08), (13, 102, 1.16))):
    nm = f"Wheat_Clump_{key}"
    asset(nm, wheat_clump(nm + "_LOD0", n, seed, h, 0), wheat_clump(nm + "_LOD1", n, seed, h, 1))


# ---------- 2. Road segment (10 m, tiles along Blender Y = Unity Z) ----------
# Axes after export: Unity (x, y, z) = Blender (-x, z, -y); asset fronts face Blender -Y = Unity +Z.
def road_segment():
    b = Builder([M_DIRT, M_RUT, M_VERGE])
    bm = b.bm
    # cross-section (x, z, material of the strip to the right of this column)
    prof = [(-3.0, 0.00, M_VERGE), (-2.2, 0.05, M_DIRT), (-1.45, 0.05, M_RUT), (-1.15, 0.03, M_RUT),
            (-0.85, 0.05, M_DIRT), (0.0, 0.06, M_DIRT), (0.85, 0.05, M_RUT), (1.15, 0.03, M_RUT),
            (1.45, 0.05, M_DIRT), (2.2, 0.05, M_VERGE), (3.0, 0.00, None)]
    ys = [-5.0, -2.5, 0.0, 2.5, 5.0]
    rr = random.Random(11)
    grid = []
    for yi, y in enumerate(ys):
        row = []
        for xi, (x, z, _) in enumerate(prof):
            dz = 0.0 if yi in (0, len(ys) - 1) or xi in (0, len(prof) - 1) else rr.uniform(-0.015, 0.015)
            row.append(bm.verts.new((x, y, z + dz)))
        grid.append(row)
    for yi in range(len(ys) - 1):
        for xi in range(len(prof) - 1):
            f = bm.faces.new((grid[yi][xi], grid[yi][xi + 1], grid[yi + 1][xi + 1], grid[yi + 1][xi]))
            f.material_index = b.mi(prof[xi][2])

    def uvf(me, uvl):  # U across 0..1 (6 m), V along 0..1 (10 m): tiles exactly
        for li, lp in enumerate(me.loops):
            co = me.vertices[lp.vertex_index].co
            uvl.data[li].uv = ((co.x + 3.0) / 6.0, (co.y + 5.0) / 10.0)

    o = finish("Road_Segment", b, origin="keep", uv=uvf)
    return o


asset("Road_Segment", road_segment())


# ---------- 3. Utility pole + wire span ----------
POLE_SPACING = 32.0
WIRE_Z = 8.5
WIRE_X = (-1.0, 0.0, 1.0)


def pole():
    b = Builder([M_POLE])
    b.cyl(Matrix.Translation((0, 0, 4.5)), 0.16, 0.11, 9.0, 6, M_POLE)
    b.box((0, 0, 8.2), (2.4, 0.14, 0.14), M_POLE)
    for sx in WIRE_X:
        b.box((sx, 0, 8.4), (0.08, 0.08, 0.25), M_POLE)
    return finish("Pole_Utility", b)


def wire_span(name, length, sag, segs=8):
    b = Builder([M_WIRE])
    bm = b.bm
    r = 0.02
    for wx in WIRE_X:
        rings = []
        for p in range(segs + 1):
            t = p / segs
            # runs along Blender -Y = Unity +Z, so transform.LookAt(next pole) aims the span
            c = Vector((wx, -t * length, WIRE_Z - math.sin(t * math.pi) * sag))
            rings.append([bm.verts.new(c + Vector((math.cos(a) * r, 0, math.sin(a) * r))) for a in (0, 2.09, 4.19)])
        for p in range(segs):
            for k in range(3):
                bm.faces.new((rings[p][k], rings[p][(k + 1) % 3], rings[p + 1][(k + 1) % 3], rings[p + 1][k]))
    # origin = the start pole's base (0,0,0): put the span on a pole, aim it at the next one
    return finish(name, b, origin="keep")


asset("Pole_Utility", pole())
asset("Pole_WireSpan", wire_span("Pole_WireSpan", POLE_SPACING, 1.1))


# ---------- 4. Rusted car (front = -Y in Blender = +Z forward in Unity) ----------
def car_rusted():
    b = Builder([M_RUST, M_GLASS, M_TYRE])
    b.box((0, 0, 0.62), (1.8, 4.3, 0.62), M_RUST)                                  # body
    b.box((0, -1.75, 0.98), (1.7, 0.8, 0.12), M_RUST, rot=(math.radians(-8), 0, 0))  # hood crumple
    b.box((0, 0.15, 1.2), (1.6, 2.1, 0.55), M_GLASS, taper_top=(0.86, 0.78))       # cabin: windows dark
    b.box((0, 0.25, 1.49), (1.36, 1.55, 0.06), M_RUST)                              # roof
    for sx in (-0.86, 0.86):
        for sy in (-1.35, 1.35):
            b.cyl(Matrix.Translation((sx, sy, 0.34)) @ Euler((0, math.pi / 2, 0)).to_matrix().to_4x4(),
                  0.34, 0.34, 0.22, 8, M_TYRE)
    return finish("Car_Rusted", b)


asset("Car_Rusted", car_rusted())


# ---------- 5. Ruined towers ----------
def apply_bite(o, cutters):
    """Boolean-difference cutter boxes out of o, then bake to plain geometry."""
    for i, (loc, size, rot) in enumerate(cutters):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Diagonal((*size, 1)))
        me = bpy.data.meshes.new(f"_cut{i}")
        bm.to_mesh(me); bm.free()
        cut = bpy.data.objects.new(f"_cut{i}", me)
        sc.collection.objects.link(cut)
        cut.location = loc
        cut.rotation_euler = rot
        mod = o.modifiers.new(f"Bite{i}", "BOOLEAN")
        mod.object = cut
        mod.operation = "DIFFERENCE"
        try:
            mod.solver = "EXACT"
        except TypeError:
            pass
        # the tower is a pile of overlapping boxes: without these the exact solver drops most of it
        mod.use_self = True
        mod.use_hole_tolerant = True
    sc.collection.objects.link(o)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    for m in list(o.modifiers):
        bpy.data.objects.remove(m.object, do_unlink=True)
        o.modifiers.remove(m)
    old = o.data
    o.data = me
    me.name = o.name
    bpy.data.meshes.remove(old)
    sc.collection.objects.unlink(o)
    # re-triangulate (boolean output has n-gons) and keep flat shading
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    for f in bm.faces:
        f.smooth = False
    bm.to_mesh(me); bm.free()
    # the boolean may add an empty slot for the cutter's (missing) material; cut faces use index 0
    for poly in me.polygons:
        if me.materials[poly.material_index] is None:
            poly.material_index = 0
    while me.materials and me.materials[-1] is None:
        me.materials.pop()
    # fix vertex colours on new faces (boolean interpolates; snap to material colour)
    ca = me.color_attributes["Col"]
    for poly in me.polygons:
        for li in poly.loop_indices:
            ca.data[li].color_srgb = (*me.materials[poly.material_index]["srgb"], 1.0)
    uvl = me.uv_layers[0]
    for poly in me.polygons:
        n = poly.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uvl.data[li].uv = (co.y, co.z) if ax == 0 else (co.x, co.z) if ax == 1 else (co.x, co.y)
    return o


def tower(name, seed, w, d, h, solid_frac, bites):
    R = random.Random(seed)
    b = Builder([M_CONC, M_CONC_D])
    solid_h = h * solid_frac
    b.box((0, 0, solid_h / 2), (w, d, solid_h), M_CONC)
    # exposed floor slabs + columns above the solid part, each one shrinking/shifted (eaten away)
    z, frac = solid_h, 1.0
    nfl = R.randint(4, 7)
    for f in range(nfl):
        frac *= R.uniform(0.84, 0.97)
        sw, sd = w * frac, d * R.uniform(0.7, 1.0)
        ox = (w - sw) / 2 * R.choice((-1, 1))
        oy = (d - sd) / 2 * R.choice((-1, 1))
        b.box((ox, oy, z + 0.25), (sw, sd, 0.5), M_CONC_D)
        if f < nfl - 1:
            for cxk in (-0.45, -0.15, 0.15, 0.45):
                for cyk in (-0.4, 0.4):
                    if R.random() < 0.75:
                        b.box((ox + cxk * sw, oy + cyk * sd, z + 2.25), (2.2, 2.2, 3.5), M_CONC_D)
        z += 4.0
    o = finish(name, b)
    cutters = []
    for (fx, fy, fz, sx, sy, sz) in bites:
        cutters.append(((w * fx, d * fy, solid_h * fz), (w * sx, d * sy, solid_h * sz),
                        (R.uniform(-.4, .4), R.uniform(-.4, .4), R.uniform(-.7, .7))))
    return apply_bite(o, cutters)


asset("Ruin_Tower_A", tower("Ruin_Tower_A", 21, 16, 14, 110, 0.78, [(0.5, -0.45, 0.85, 0.8, 0.8, 0.35)]))
asset("Ruin_Tower_B", tower("Ruin_Tower_B", 22, 30, 24, 64, 0.70,
                            [(-0.5, -0.5, 0.9, 0.9, 0.7, 0.45), (0.55, 0.3, 0.55, 0.4, 0.5, 0.25)]))
asset("Ruin_Tower_C", tower("Ruin_Tower_C", 23, 14, 13, 150, 0.62,
                            [(0.5, -0.4, 0.95, 1.1, 1.0, 0.25), (-0.5, 0.45, 0.6, 0.5, 0.6, 0.15)]))


# ---------- 6. Broken overpass (spans X, the road passes under it along Y; origin = road centre) ----------
def overpass():
    R = random.Random(31)
    b = Builder([M_CONC, M_CONC_D])
    for x in (-14, 14):
        b.box((x, 0, 4.5), (2.2, 2.2, 9), M_CONC)
        b.box((x, 0, 9.3), (3.2, 9.5, 0.8), M_CONC_D)
    b.box((-24, 0, 10.3), (24, 9, 1.3), M_CONC)                                       # intact span left
    b.box((-6.5, 0, 9.6), (11, 9, 1.3), M_CONC, rot=(0, math.radians(-14), 0.03))     # cracked, sagging
    b.box((9.5, 1, 4.8), (17, 9, 1.3), M_CONC, rot=(0.05, math.radians(-33), 0.06))   # fallen into the gap
    b.box((30, 0, 10.3), (24, 9, 1.3), M_CONC)                                        # intact span right
    b.box((-24, -4.3, 11.3), (24, 0.3, 0.8), M_CONC_D)                                # railings
    b.box((30, 4.3, 11.3), (24, 0.3, 0.8), M_CONC_D)
    for k in range(10):  # rubble under the gap
        b.box((R.uniform(3, 20), R.uniform(-6, 6), 0.3),
              (R.uniform(.8, 3), R.uniform(.8, 3), R.uniform(.5, 1.5)), M_CONC_D,
              rot=(R.uniform(-.4, .4), R.uniform(-.4, .4), R.uniform(0, 3)))
    # the origin is the road centre on the ground, not the bbox centre
    bm = b.bm
    return finish("Overpass_Broken", b, origin="keep")


asset("Overpass_Broken", overpass())


# ---------- 7. Debris chunks (origin = centre: they float and spin) ----------
def debris_slab(name, seed):
    R = random.Random(seed)
    b = Builder([M_CONC, M_REBAR])
    b.box((0, 0, 0), (R.uniform(2.5, 4), R.uniform(1.6, 2.6), 0.35), M_CONC, rot=(0, 0, 0))
    for r in range(4):
        b.box((R.uniform(-1, 1), R.uniform(-0.6, 0.6), R.uniform(-0.05, 0.05)), (0.05, R.uniform(2.6, 3.6), 0.05),
              M_REBAR, rot=(R.uniform(-.15, .15), 0, R.uniform(-.4, .4)))
    return finish(name, b, origin="center")


def debris_rock(name, seed, squash, m):
    R = random.Random(seed)
    b = Builder([m])
    b.rock((0, 0, 0), 1.0, 0.35, R, m, squash)
    return finish(name, b, origin="center")


def debris_wall(name, seed):
    """A wall fragment: a slab with one corner sheared off."""
    R = random.Random(seed)
    b = Builder([M_CONC])
    bm = b.bm
    vs = b.box((0, 0, 0), (2.4, 0.3, 1.8), M_CONC)
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    res = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-4, plane_co=(0.5, 0, 0.3),
                                 plane_no=Vector((1, 0.1, 1.2)).normalized(), clear_outer=True)
    edges = [e for e in res["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    bmesh.ops.edgeloop_fill(bm, edges=edges)
    for v in bm.verts:
        v.co += Vector((0, R.uniform(-0.04, 0.04), 0))
    return finish(name, b, origin="center")


asset("Debris_Chunk_A", debris_slab("Debris_Chunk_A", 41))
asset("Debris_Chunk_B", debris_rock("Debris_Chunk_B", 42, (1.0, 1.0, 1.0), M_CONC_D))
asset("Debris_Chunk_C", debris_rock("Debris_Chunk_C", 43, (1.6, 1.0, 0.55), M_CONC))
asset("Debris_Chunk_D", debris_wall("Debris_Chunk_D", 44))


# ---------- 8. Ground tile (40 x 40 m, flat edges so tiles meet; faint interior undulation) ----------
def ground_tile(size=40.0, n=10):
    R = random.Random(51)
    b = Builder([M_GROUND])
    bm = b.bm
    grid = []
    for j in range(n + 1):
        row = []
        for i in range(n + 1):
            x, y = -size / 2 + size * i / n, -size / 2 + size * j / n
            dz = 0.0 if i in (0, n) or j in (0, n) else R.uniform(-0.12, 0.0)  # never above 0: the road sits on 0
            row.append(bm.verts.new((x, y, dz)))
        grid.append(row)
    for j in range(n):
        for i in range(n):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))

    def uvf(me, uvl):
        for li, lp in enumerate(me.loops):
            co = me.vertices[lp.vertex_index].co
            uvl.data[li].uv = (co.x / size + 0.5, co.y / size + 0.5)

    return finish("Ground_Tile", b, origin="keep", uv=uvf)


asset("Ground_Tile", ground_tile())


# ---------- export ----------
os.makedirs(OUT_FBX, exist_ok=True)
os.makedirs(os.path.dirname(OUT_BLEND), exist_ok=True)
sc.render.use_freestyle = False  # never on this content: Freestyle on instanced wheat runs Blender out of memory

rows = []
for name, objs in ASSETS:
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    path = os.path.join(OUT_FBX, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", global_scale=1.0,
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", use_mesh_modifiers=True, use_triangles=True,
        colors_type="SRGB", use_tspace=False, add_leaf_bones=False,
        bake_anim=False, path_mode="AUTO", embed_textures=False)
    for o in objs:
        me = o.data
        tris = sum(len(p.vertices) - 2 for p in me.polygons)
        dims = o.dimensions
        rows.append((name, o.name, tris, len(me.vertices), tuple(round(d, 2) for d in dims),
                     [m.name for m in me.materials]))

print("\nASSET TABLE")
for r in rows:
    print("|".join(str(x) for x in r))

bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND, compress=True)
print("saved", OUT_BLEND)
