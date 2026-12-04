# Builds every piece of furniture for the crew's flat into SourceArt/Furniture.blend
# (collection "Furniture"), one object per piece. Rerunnable: replaces the pieces it makes.
#
# Conventions (match Character.blend): metres, Z up, the piece's front faces +Y (Unity +Z), so
# seen from the front its right-hand side is -X;
# origin at the middle of its footprint on the floor (or on the surface it stands on).
# Low-poly and flat shaded; corners rounded with a bevel or two so they catch the light.
# Each material is "M_Fur_<Name>"; FurnitureKit.cs remaps them onto the game's materials.
# Run inside Blender: exec(open(r"...\SourceArt\furniture.py").read())

import bpy, bmesh, math
from mathutils import Vector, Matrix

COLOURS = {
    "Wood": (0.56, 0.35, 0.21), "WoodLight": (0.7, 0.47, 0.28), "Dark": (0.13, 0.14, 0.17),
    "Metal": (0.22, 0.25, 0.31), "Chrome": (0.78, 0.8, 0.84), "Screen": (0.93, 0.96, 1.0),
    "KeyCap": (0.86, 0.87, 0.9), "Orange": (1.0, 0.54, 0.17), "Coffee": (0.25, 0.14, 0.08),
    "Bulb": (1.0, 0.89, 0.66), "Fabric": (0.31, 0.5, 0.75), "Couch": (0.89, 0.61, 0.23),
    "Cushion": (0.96, 0.76, 0.42), "Patch": (0.55, 0.37, 0.61), "Counter": (0.86, 0.84, 0.8),
    "Cabinet": (0.91, 0.85, 0.72), "White": (0.98, 0.97, 0.94), "Glass": (0.1, 0.13, 0.17),
    "Mattress": (0.95, 0.94, 0.9), "Blanket": (0.31, 0.5, 0.75), "Shade": (0.98, 0.95, 0.88),
    "Diffuser": (1.0, 0.93, 0.78), "RugBase": (0.27, 0.36, 0.55), "RugBorder": (0.93, 0.86, 0.7),
    "RugAccent": (0.85, 0.45, 0.3), "Cardboard": (0.78, 0.6, 0.4), "Grease": (0.6, 0.42, 0.24),
    "ClothBlue": (0.31, 0.5, 0.75), "ClothPink": (0.96, 0.61, 0.76), "ClothWhite": (0.95, 0.94, 0.9),
    "ClothGreen": (0.38, 0.69, 0.31), "Sole": (0.95, 0.95, 0.93), "CanRed": (0.85, 0.25, 0.23),
    "ConeOrange": (1.0, 0.45, 0.1), "Cork": (0.76, 0.58, 0.38), "NoteYellow": (0.98, 0.88, 0.35),
    "NoteBlue": (0.6, 0.8, 0.95), "PinRed": (0.85, 0.2, 0.2), "Terracotta": (0.77, 0.42, 0.27), "Soil": (0.24, 0.16, 0.11), "DeadLeaf": (0.61, 0.48, 0.24),
    "Velvet": (0.15, 0.42, 0.4), "VelvetLight": (0.22, 0.52, 0.49), "Mustard": (0.93, 0.7, 0.2),
    "Leaf": (0.25, 0.58, 0.27), "LeafDark": (0.16, 0.42, 0.2), "Water": (0.45, 0.78, 0.92),
    "Gravel": (0.85, 0.78, 0.62), "FishOrange": (1.0, 0.5, 0.12), "Neon": (1.0, 0.3, 0.7),
    "NeonYellow": (1.0, 0.85, 0.3), "TvScreen": (0.3, 0.55, 0.95), "Duvet": (0.96, 0.88, 0.72),
    "Brass": (0.8, 0.64, 0.3),
}

def material(name):
    full = "M_Fur_" + name
    m = bpy.data.materials.get(full) or bpy.data.materials.new(full)
    m.diffuse_color = (*COLOURS[name], 1.0)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf: bsdf.inputs["Base Color"].default_value = (*COLOURS[name], 1.0)
    return m


class Piece:
    def __init__(self, name):
        self.name, self.bm, self.mats = name, bmesh.new(), []
        self.inside = set()   # faces whose normals are left as made (inside-out or open shapes)

    def _mi(self, mat):
        if mat not in self.mats: self.mats.append(mat)
        return self.mats.index(mat)

    def _tag(self, before, mat):
        mi = self._mi(mat)
        for f in set(self.bm.faces) - before: f.material_index = mi

    def box(self, mat, c, size, r=0.0, seg=1, rot=None):
        """A box (centre c, full size), corners rounded by r. rot: Matrix (3x3) about the centre."""
        bm, before = self.bm, set(self.bm.faces)
        m = Matrix.Translation(Vector(c)) @ (rot.to_4x4() if rot else Matrix.Identity(4)) @ \
            Matrix.Diagonal((*size, 1.0))
        geom = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
        if r > 0:
            vs = set(geom["verts"])
            edges = [e for e in bm.edges if e.verts[0] in vs and e.verts[1] in vs]
            bmesh.ops.bevel(bm, geom=edges, offset=min(r, min(size) * 0.49), segments=seg,
                            affect='EDGES', profile=0.5, clamp_overlap=True)
        self._tag(before, mat)

    def cyl(self, mat, base, r, h, segs=12, r2=None, axis=None):
        """Cylinder (or frustum, top radius r2) standing on base along axis (default +Z)."""
        bm, before = self.bm, set(self.bm.faces)
        axis = Vector(axis or (0, 0, 1)).normalized()
        rot = Vector((0, 0, 1)).rotation_difference(axis).to_matrix().to_4x4()
        m = Matrix.Translation(Vector(base) + axis * h / 2) @ rot
        bmesh.ops.create_cone(bm, cap_ends=True, segments=segs, radius1=r, radius2=r if r2 is None else r2,
                              depth=h, matrix=m)
        self._tag(before, mat)

    def ball(self, mat, c, r, scale=(1, 1, 1)):
        bm, before = self.bm, set(self.bm.faces)
        m = Matrix.Translation(Vector(c)) @ Matrix.Diagonal((*scale, 1.0))
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=r, matrix=m)
        self._tag(before, mat)

    def tube(self, mat, pts, radii, segs=8, flat=1.0, up=(0, 0, 1)):
        """A tapered tube through pts with rounded ends; flat < 1 squashes it along 'up'."""
        bm, before = self.bm, set(self.bm.faces)
        pts = [Vector(p) for p in pts]
        rings = []
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            ref = Vector(up) if abs(t.dot(Vector(up))) < 0.9 else Vector((1, 0, 0))
            b = (ref - t * ref.dot(t)).normalized(); a = t.cross(b)
            rings.append([bm.verts.new(p + (a * math.cos(2 * math.pi * k / segs) +
                                            b * math.sin(2 * math.pi * k / segs) * flat) * radii[i])
                          for k in range(segs)])
        for A, B in zip(rings, rings[1:]):
            for k in range(segs):
                j = (k + 1) % segs
                bm.faces.new((A[k], A[j], B[j], B[k]))
        for loop, p, d, r in ((rings[0], pts[0], (pts[0] - pts[1]).normalized(), radii[0]),
                              (rings[-1], pts[-1], (pts[-1] - pts[-2]).normalized(), radii[-1])):
            pv = bm.verts.new(p + d * r * 0.6)
            for k in range(segs):
                bm.faces.new((loop[k], loop[(k + 1) % segs], pv))
        self._tag(before, mat)

    def quad(self, mat, corners):
        before = set(self.bm.faces)
        self.bm.faces.new([self.bm.verts.new(Vector(c)) for c in corners])
        self._tag(before, mat)

    def finish(self, layout):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
        bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f not in self.inside])
        old = bpy.data.objects.get(self.name)
        if old:
            me_old = old.data; bpy.data.objects.remove(old)
            if me_old.users == 0: bpy.data.meshes.remove(me_old)
        me = bpy.data.meshes.new(self.name)
        bm.to_mesh(me); bm.free()
        for m in self.mats: me.materials.append(material(m))
        for p in me.polygons: p.use_smooth = False
        ob = bpy.data.objects.new(self.name, me)
        COL.objects.link(ob)
        ob.location = layout
        return ob


def Rx(deg): return Matrix.Rotation(math.radians(deg), 3, 'X')
def Rz(deg): return Matrix.Rotation(math.radians(deg), 3, 'Z')


COL = bpy.data.collections.get("Furniture")
if COL is None:
    COL = bpy.data.collections.new("Furniture"); bpy.context.scene.collection.children.link(COL)
made = []
def put(p, x, y=0.0): made.append(p.finish((x, y, 0.0)).name)


# ---------- Computer corner ----------

def desk():
    p = Piece("Desk")
    p.box("Wood", (0, 0, 0.765), (1.6, 0.75, 0.05), r=0.012, seg=2)            # top, surface at 0.79
    p.box("Wood", (-0.59, -0.01, 0.37), (0.4, 0.68, 0.74), r=0.01)             # drawer pedestal (left)
    for z in (0.62, 0.39, 0.15):
        p.box("WoodLight", (-0.59, 0.335, z), (0.36, 0.02, 0.2), r=0.008)
        p.box("Metal", (-0.59, 0.352, z + 0.05), (0.12, 0.02, 0.018), r=0.006)
    for y in (-0.3, 0.3):                                                     # legs (right)
        p.box("Wood", (0.73, y, 0.37), (0.06, 0.06, 0.74), r=0.01)
    p.box("Wood", (0.73, 0, 0.12), (0.04, 0.6, 0.04), r=0.008)                # foot rail
    p.box("Wood", (0.17, -0.33, 0.52), (1.08, 0.02, 0.4), r=0.006)            # modesty panel
    return p

def monitor():
    p = Piece("Monitor")
    p.box("Dark", (0, -0.03, 0.01), (0.32, 0.22, 0.02), r=0.008)
    p.box("Dark", (0, -0.07, 0.21), (0.07, 0.03, 0.4), r=0.01)
    p.box("Dark", (0, -0.015, 0.53), (1.02, 0.05, 0.62), r=0.012, seg=2)      # bezel, front at y 0.01
    p.box("Dark", (0, -0.06, 0.5), (0.6, 0.06, 0.36), r=0.02)
    # The screen: one face, wound to face +Y and kept that way (normals aren't recalculated).
    before = set(p.bm.faces)
    p.quad("Screen", [(-0.47, 0.012, 0.8), (0.47, 0.012, 0.8), (0.47, 0.012, 0.26), (-0.47, 0.012, 0.26)])
    p.inside.update(set(p.bm.faces) - before)
    return p

def keyboard():
    p = Piece("Keyboard")
    p.box("Dark", (0, 0, 0.011), (0.46, 0.16, 0.022), r=0.006)
    for row in range(4):
        for k in range(12):
            p.box("KeyCap", (-0.198 + k * 0.036, 0.05 - row * 0.034, 0.025), (0.03, 0.028, 0.008))
    p.box("KeyCap", (0, -0.088 + 0.0, 0.025), (0.2, 0.012, 0.008))
    return p

def mouse():
    p = Piece("Mouse")
    p.box("Dark", (0, 0, 0.015), (0.06, 0.1, 0.03), r=0.014, seg=2)
    return p

def mug():
    p = Piece("Mug")
    p.cyl("Orange", (0, 0, 0), 0.045, 0.1, segs=10)
    p.cyl("Coffee", (0, 0, 0.1), 0.037, 0.003, segs=10)
    p.tube("Orange", [(0.04, 0, 0.08), (0.072, 0, 0.075), (0.075, 0, 0.035), (0.04, 0, 0.025)],
           [0.009] * 4, segs=6, up=(0, 1, 0))
    return p

def desk_lamp():
    p = Piece("DeskLamp")
    p.cyl("Metal", (0, 0, 0), 0.08, 0.02, segs=12)
    p.tube("Metal", [(0, -0.02, 0.02), (0, -0.04, 0.24), (0, 0.06, 0.41), (0, 0.12, 0.38)], [0.012] * 4, segs=6)
    p.cyl("Metal", (0, 0.13, 0.42), 0.035, 0.11, segs=10, r2=0.085, axis=(0, 0.35, -1))  # shade, opening down-front
    p.ball("Bulb", (0, 0.15, 0.35), 0.035)
    return p

def office_chair():
    p = Piece("OfficeChair")
    for i in range(5):
        a = math.radians(90 + i * 72)
        d = Vector((math.cos(a), math.sin(a), 0))
        p.tube("Dark", [(0, 0, 0.09), d * 0.29 + Vector((0, 0, 0.065))], [0.022, 0.018], segs=6)
        p.box("Dark", d * 0.29 + Vector((0, 0, 0.03)), (0.035, 0.05, 0.05), r=0.016, rot=Rz(i * 72))
    p.cyl("Dark", (0, 0, 0.05), 0.055, 0.06, segs=10)
    p.cyl("Chrome", (0, 0, 0.1), 0.024, 0.33, segs=10)
    p.box("Dark", (0, 0, 0.425), (0.3, 0.3, 0.03), r=0.01)
    p.box("Fabric", (0, 0.02, 0.47), (0.5, 0.48, 0.08), r=0.03, seg=2)
    back = Rx(-8)
    p.box("Dark", (0, -0.25, 0.62), (0.06, 0.03, 0.3), r=0.01, rot=back)
    p.box("Fabric", (0, -0.27, 0.84), (0.46, 0.07, 0.5), r=0.035, seg=2, rot=back)
    for s in (-1, 1):
        p.box("Dark", (s * 0.26, 0.0, 0.55), (0.03, 0.04, 0.2), r=0.008)
        p.box("Dark", (s * 0.26, 0.03, 0.665), (0.06, 0.24, 0.03), r=0.012)
    return p

# ---------- Lounge ----------

def couch():
    p = Piece("Couch")
    p.box("Couch", (0, 0, 0.26), (2.3, 0.9, 0.3), r=0.04, seg=2)               # base, 0.11..0.41
    for x in (-1.05, 1.05):
        for y in (-0.36, 0.36):
            p.cyl("Wood", (x, y, 0), 0.025, 0.11, segs=8, r2=0.035)
    for s in (-1, 1):
        p.box("Couch", (s * 1.04, 0.0, 0.5), (0.24, 0.92, 0.4), r=0.08, seg=3)  # arms up to 0.7
    p.box("Couch", (0, -0.36, 0.62), (2.08, 0.2, 0.5), r=0.06, seg=2)           # back up to 0.87
    for s in (-1, 1):
        p.box("Cushion", (s * 0.46, 0.06, 0.47), (0.9, 0.74, 0.14), r=0.05, seg=2)
        p.box("Cushion", (s * 0.46, -0.21, 0.69), (0.88, 0.16, 0.36), r=0.06, seg=2, rot=Rx(-10))
    p.box("Patch", (0.62, 0.14, 0.543), (0.28, 0.24, 0.008), r=0.004, rot=Rz(8))
    return p

def coffee_table():
    p = Piece("CoffeeTable")
    p.box("Wood", (0, 0, 0.405), (1.1, 0.56, 0.05), r=0.015, seg=2)           # surface at 0.43
    p.box("Wood", (0, 0, 0.12), (0.96, 0.44, 0.025), r=0.008)
    for x in (-0.5, 0.5):
        for y in (-0.22, 0.22):
            p.box("Wood", (x, y, 0.19), (0.05, 0.05, 0.38), r=0.01)
    return p

# ---------- Kitchenette ----------

def kitchen_counter():
    p = Piece("KitchenCounter")                     # 2.4 long (x), 0.62 deep, worktop at 0.92
    p.box("Dark", (0, -0.05, 0.05), (2.36, 0.5, 0.1))
    # Carcass, open on top (the worktop covers it), so the sink basin can sit inside.
    before = set(p.bm.faces)
    bmesh.ops.create_cube(p.bm, size=1.0, matrix=Matrix.Translation((0, -0.02, 0.49)) @ Matrix.Diagonal((2.4, 0.58, 0.78, 1.0)))
    top = max(set(p.bm.faces) - before, key=lambda f: f.calc_center_median().z)
    bmesh.ops.delete(p.bm, geom=[top], context='FACES_ONLY')
    p._tag(before, "Wood")
    p.inside.update(set(p.bm.faces) - before)   # keep create_cube's outward normals
    for i in range(4):
        x = -0.9 + i * 0.6
        p.box("Cabinet", (x, 0.275, 0.43), (0.56, 0.02, 0.6), r=0.01)
        p.box("Cabinet", (x, 0.275, 0.81), (0.56, 0.02, 0.13), r=0.008)
        p.box("Chrome", (x, 0.29, 0.81), (0.14, 0.02, 0.016), r=0.006)
        hx = x + (0.22 if i % 2 == 0 else -0.22)
        p.box("Chrome", (hx, 0.29, 0.62), (0.016, 0.02, 0.12), r=0.006)
    # Worktop round the sink hole (x 0.06..0.54, y -0.17..0.17).
    sx0, sx1, sy0, sy1, z = 0.06, 0.54, -0.17, 0.17, 0.9
    y0, y1 = -0.31, 0.33
    p.box("Counter", ((-1.22 + sx0) / 2, (y0 + y1) / 2, z), (sx0 + 1.22, y1 - y0, 0.04), r=0.006)
    p.box("Counter", ((sx1 + 1.22) / 2, (y0 + y1) / 2, z), (1.22 - sx1, y1 - y0, 0.04), r=0.006)
    p.box("Counter", ((sx0 + sx1) / 2, (sy1 + y1) / 2, z), (sx1 - sx0, y1 - sy1, 0.04))
    p.box("Counter", ((sx0 + sx1) / 2, (y0 + sy0) / 2, z), (sx1 - sx0, sy0 - y0, 0.04))
    # Basin: an open steel tub, seen from inside (a box turned inside out, minus its lid).
    b, t = 0.74, 0.92
    bm, before = p.bm, set(p.bm.faces)
    geom = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(((sx0 + sx1) / 2, 0, (b + t) / 2)) @
                                 Matrix.Diagonal((sx1 - sx0, sy1 - sy0, t - b, 1.0)))
    tub = [f for f in set(bm.faces) - before]
    lid = max(tub, key=lambda f: f.calc_center_median().z)
    bmesh.ops.delete(bm, geom=[lid], context='FACES_ONLY')
    tub = [f for f in set(bm.faces) - before]
    bmesh.ops.reverse_faces(bm, faces=tub)
    p._tag(before, "Chrome")
    p.inside.update(tub)
    p.cyl("Dark", ((sx0 + sx1) / 2, 0, b + 0.002), 0.025, 0.002, segs=8)
    # Gooseneck tap behind the sink.
    p.cyl("Chrome", (0.3, -0.24, 0.92), 0.025, 0.04, segs=10)
    p.tube("Chrome", [(0.3, -0.24, 0.95), (0.3, -0.24, 1.16), (0.3, -0.18, 1.22), (0.3, -0.1, 1.15)],
           [0.014] * 4, segs=8)
    p.box("Chrome", (0.36, -0.24, 0.99), (0.08, 0.02, 0.02), r=0.008)
    return p

def kitchen_wall_unit():
    p = Piece("KitchenWallUnit")                    # hangs with its bottom at the origin
    p.box("Wood", (0, 0, 0.33), (2.2, 0.34, 0.66), r=0.008)
    for i in range(4):
        x = -0.825 + i * 0.55
        p.box("Cabinet", (x, 0.175, 0.33), (0.52, 0.02, 0.6), r=0.01)
        hx = x + (0.2 if i % 2 == 0 else -0.2)
        p.box("Chrome", (hx, 0.19, 0.1), (0.016, 0.02, 0.1), r=0.006)
    return p

def microwave():
    p = Piece("Microwave")
    p.box("White", (0, 0, 0.15), (0.48, 0.36, 0.28), r=0.02, seg=2)
    p.box("Glass", (0.06, 0.177, 0.15), (0.3, 0.02, 0.18), r=0.01)
    p.box("Dark", (-0.17, 0.177, 0.15), (0.09, 0.02, 0.22), r=0.008)
    for z in (0.21, 0.16, 0.11):
        p.cyl("Chrome", (-0.17, 0.185, z), 0.012, 0.012, segs=8, axis=(0, 1, 0))
    for x in (-0.2, 0.2):
        for y in (-0.14, 0.14):
            p.box("Dark", (x, y, 0.006), (0.03, 0.03, 0.012))
    return p

def fridge():
    p = Piece("Fridge")
    p.box("Dark", (0, -0.02, 0.04), (0.66, 0.62, 0.08))
    p.box("White", (0, 0, 0.97), (0.72, 0.7, 1.8), r=0.05, seg=2)              # 0.07..1.87, front y 0.35
    p.box("Dark", (0, 0.351, 1.32), (0.68, 0.01, 0.012))                       # freezer door line
    for z0, z1 in ((0.85, 1.2), (1.4, 1.6)):
        p.box("Chrome", (0.29, 0.375, (z0 + z1) / 2), (0.03, 0.03, z1 - z0), r=0.012, seg=2)
        for z in (z0, z1):
            p.box("Chrome", (0.29, 0.36, z), (0.025, 0.03, 0.025), r=0.008)
    return p

# ---------- Bed corner ----------

def mattress():
    p = Piece("Mattress")                           # 1.4 x 2.0, head at -y
    p.box("Mattress", (0, 0, 0.11), (1.4, 2.0, 0.22), r=0.06, seg=2)
    p.box("Mattress", (0, -0.72, 0.28), (0.64, 0.38, 0.14), r=0.065, seg=3, rot=Rz(-6))  # pillow
    # Blanket: a rumpled sheet over the lower two thirds, slipping off the sides.
    bm, before = p.bm, set(p.bm.faces)
    nx, ny = 12, 12
    x0, x1, y0, y1 = -0.84, 0.84, -0.42, 1.06
    grid = []
    for j in range(ny + 1):
        row = []
        for i in range(nx + 1):
            x = x0 + (x1 - x0) * i / nx; y = y0 + (y1 - y0) * j / ny
            over = max(0.0, abs(x) - 0.7)
            z = 0.265 + 0.018 * math.sin(x * 7 + y * 3) * math.cos(y * 5 - x) - over * 1.4
            if y > 1.0: z -= (y - 1.0) * 1.6
            z = max(z, 0.02)
            row.append(bm.verts.new((x * (1 if over == 0 else 0.98), y, z)))
        grid.append(row)
    faces = []
    for j in range(ny):
        for i in range(nx):
            faces.append(bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])))
    bmesh.ops.solidify(bm, geom=faces, thickness=0.025)
    p._tag(before, "Blanket")
    return p

# ---------- Odds and ends ----------

def floor_lamp():
    p = Piece("FloorLamp")
    p.cyl("Metal", (0, 0, 0), 0.16, 0.03, segs=14, r2=0.14)
    p.cyl("Metal", (0, 0, 0.03), 0.014, 1.38, segs=8)
    p.cyl("Shade", (0, 0, 1.36), 0.24, 0.3, segs=14, r2=0.15)
    p.ball("Bulb", (0, 0, 1.43), 0.05)
    return p

def dead_plant():
    p = Piece("DeadPlant")
    p.cyl("Terracotta", (0, 0, 0), 0.13, 0.32, segs=12, r2=0.17)
    p.cyl("Terracotta", (0, 0, 0.3), 0.19, 0.06, segs=12)
    p.cyl("Soil", (0, 0, 0.33), 0.16, 0.02, segs=12)
    p.tube("DeadLeaf", [(0, 0, 0.34), (0.01, 0.0, 0.55), (-0.02, 0.01, 0.7)], [0.012, 0.01, 0.007], segs=6)
    for i, (ang, reach, top) in enumerate(((10, 0.34, 0.62), (85, 0.3, 0.55), (160, 0.36, 0.66),
                                          (230, 0.28, 0.5), (300, 0.33, 0.6), (40, 0.2, 0.72))):
        d = Vector((math.cos(math.radians(ang)), math.sin(math.radians(ang)), 0))
        pts = [Vector((0, 0, 0.36)), d * reach * 0.3 + Vector((0, 0, top)), d * reach * 0.75 + Vector((0, 0, top - 0.05)),
               d * reach + Vector((0, 0, top - 0.22 - i * 0.02))]
        p.tube("DeadLeaf", pts, [0.01, 0.03, 0.028, 0.008], segs=6, flat=0.25)
    return p

def pendant_lamp():
    p = Piece("PendantLamp")                        # origin at the ceiling; hangs down to z -0.72
    p.cyl("White", (0, 0, -0.03), 0.07, 0.03, segs=12)
    p.cyl("Dark", (0, 0, -0.5), 0.006, 0.47, segs=6)
    # Fabric drum, open at the bottom, with a glowing diffuser disc across it.
    bm, before = p.bm, set(p.bm.faces)
    bmesh.ops.create_cone(bm, cap_ends=False, segments=16, radius1=0.3, radius2=0.26, depth=0.24,
                          matrix=Matrix.Translation((0, 0, -0.6)))
    drum = list(set(bm.faces) - before)
    bmesh.ops.solidify(bm, geom=drum, thickness=0.012)
    p._tag(before, "Shade")
    p.cyl("Diffuser", (0, 0, -0.7), 0.29, 0.006, segs=16)
    p.cyl("Shade", (0, 0, -0.5), 0.26, 0.008, segs=16)
    p.cyl("Dark", (0, 0, -0.52), 0.03, 0.06, segs=8)
    return p


# ---------- Clutter and decor ----------

def rug():
    p = Piece("Rug")                                # 3.4 x 2.4, flat on the floor, fringe at the short ends
    p.box("RugBase", (0, 0, 0.006), (3.4, 2.4, 0.012), r=0.004)
    for (cx, cy, sx, sy) in ((0, 1.02, 3.0, 0.08), (0, -1.02, 3.0, 0.08), (1.42, 0, 0.08, 2.12), (-1.42, 0, 0.08, 2.12)):
        p.box("RugBorder", (cx, cy, 0.0125), (sx, sy, 0.002))
    for (cx, cy, sx, sy) in ((0, 0.86, 2.7, 0.04), (0, -0.86, 2.7, 0.04), (1.27, 0, 0.04, 1.76), (-1.27, 0, 0.04, 1.76)):
        p.box("RugAccent", (cx, cy, 0.0125), (sx, sy, 0.002))
    for i, x in enumerate((-0.75, 0, 0.75)):        # three diamonds down the middle
        p.box("RugAccent" if i != 1 else "RugBorder", (x, 0, 0.0125), (0.42, 0.42, 0.002), rot=Rz(45))
        p.box("RugBase", (x, 0, 0.0135), (0.2, 0.2, 0.002), rot=Rz(45))
    for s_ in (-1, 1):
        for k in range(22):
            y = -1.1 + k * (2.2 / 21)
            p.box("RugBorder", (s_ * 1.75, y, 0.003), (0.1, 0.025, 0.006), rot=Rz(s_ * (k % 3 - 1) * 8))
    return p

def pizza_box():
    p = Piece("PizzaBox")                           # closed box, 0.42 square
    p.box("Cardboard", (0, 0, 0.025), (0.42, 0.42, 0.05), r=0.004)
    p.box("Cardboard", (0, 0.212, 0.03), (0.4, 0.006, 0.008))           # lid lip at the front
    p.cyl("Grease", (0.08, -0.06, 0.05), 0.07, 0.001, segs=9)
    p.cyl("Grease", (-0.1, 0.09, 0.05), 0.035, 0.001, segs=7)
    p.cyl("CanRed", (0, 0, 0.05), 0.1, 0.0015, segs=12)                 # printed logo disc
    return p

def pizza_stack():
    p = Piece("PizzaStack")
    for i in range(5):
        rot = Rz(i * 11 - 18)
        c = Vector((0.02 * math.sin(i * 2.1), 0.02 * math.cos(i * 1.7), 0.025 + i * 0.052))
        p.box("Cardboard", c, (0.42, 0.42, 0.05), r=0.004, rot=rot)
    p.cyl("Grease", c + Vector((0.05, -0.04, 0.025)), 0.08, 0.001, segs=9)     # on the top box
    p.cyl("CanRed", c + Vector((-0.02, 0.03, 0.025)), 0.1, 0.0015, segs=12)
    return p

def can():
    p = Piece("Can")
    p.cyl("CanRed", (0, 0, 0), 0.033, 0.115, segs=10)
    p.cyl("Chrome", (0, 0, 0.115), 0.03, 0.006, segs=10, r2=0.026)
    p.cyl("Chrome", (0, 0, 0.0), 0.031, 0.004, segs=10)
    return p

def sneaker():
    p = Piece("Sneaker")                            # toe toward +Y
    p.box("Sole", (0, 0.0, 0.015), (0.11, 0.29, 0.03), r=0.012, seg=2)
    p.box("ClothBlue", (0, -0.03, 0.06), (0.1, 0.22, 0.07), r=0.03, seg=2)
    p.box("ClothBlue", (0, 0.09, 0.045), (0.095, 0.1, 0.04), r=0.02, seg=2)
    p.box("Sole", (0, -0.13, 0.08), (0.09, 0.03, 0.09), r=0.012)        # heel tab
    for k in range(3):
        p.box("Sole", (0, 0.03 - k * 0.035, 0.097), (0.07, 0.008, 0.006))
    return p

def laundry_pile():
    p = Piece("LaundryPile")
    import random
    rnd = random.Random(4)
    cloths = ["ClothBlue", "ClothPink", "ClothWhite", "ClothGreen", "ClothBlue", "ClothWhite", "ClothPink"]
    for i, m in enumerate(cloths):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(0, 0.22)
        c = (math.cos(a) * d, math.sin(a) * d, 0.04 + i * 0.03)
        rot = Rz(rnd.uniform(0, 180)) @ Rx(rnd.uniform(-14, 14))
        p.box(m, c, (rnd.uniform(0.35, 0.5), rnd.uniform(0.25, 0.38), 0.06), r=0.025, seg=2, rot=rot)
    # A t-shirt flung on top (body plus sleeves) and a stray sock.
    p.box("ClothGreen", (0.05, 0.02, 0.25), (0.34, 0.38, 0.025), r=0.01, rot=Rz(20) @ Rx(6))
    for s_ in (-1, 1):
        p.box("ClothGreen", (0.05 + s_ * 0.2, 0.12, 0.245), (0.14, 0.12, 0.022), r=0.008, rot=Rz(20 + s_ * 25))
    p.tube("ClothWhite", [(0.32, -0.15, 0.03), (0.42, -0.1, 0.03), (0.5, -0.12, 0.03), (0.52, -0.2, 0.03)],
           [0.03, 0.032, 0.03, 0.028], segs=6, flat=0.6)
    return p

def wall_clock():
    p = Piece("WallClock")                          # hangs on a wall, face toward +Y, origin at its back centre
    p.cyl("Dark", (0, 0, 0.21), 0.21, 0.05, segs=16, axis=(0, 1, 0))
    p.box("Dark", (0, 0.0, 0.21), (0.01, 0.01, 0.01))
    p.cyl("White", (0, 0.045, 0.21), 0.185, 0.008, segs=16, axis=(0, 1, 0))
    for k in range(12):
        a = math.radians(k * 30)
        L = 0.03 if k % 3 == 0 else 0.015
        p.box("Dark", (math.sin(a) * 0.155, 0.055, 0.21 + math.cos(a) * 0.155), (0.008, 0.004, L), rot=Matrix.Rotation(-a, 3, 'Y'))
    p.box("Dark", (-0.03, 0.06, 0.24), (0.012, 0.004, 0.09), rot=Matrix.Rotation(math.radians(-50), 3, 'Y'))   # hour hand, ~10
    p.box("Dark", (0.0, 0.064, 0.15), (0.008, 0.004, 0.13), rot=Matrix.Rotation(math.radians(-5), 3, 'Y'))    # minute hand, ~half past
    p.cyl("CanRed", (0, 0.06, 0.21), 0.012, 0.008, segs=8, axis=(0, 1, 0))
    return p

def corkboard():
    p = Piece("Corkboard")                          # on a wall, face toward +Y, origin at bottom centre of its back
    p.box("Wood", (0, 0.015, 0.4), (0.9, 0.03, 0.62), r=0.006)
    p.box("Cork", (0, 0.031, 0.4), (0.82, 0.004, 0.54))
    notes = [("NoteYellow", -0.25, 0.55, 8), ("White", 0.05, 0.53, -6), ("NoteBlue", 0.27, 0.5, 4),
             ("NoteYellow", 0.22, 0.27, -10), ("White", -0.22, 0.26, 5), ("CanRed", -0.02, 0.3, 14)]
    for m, x, z, ang in notes:
        w = 0.14 if m != "White" else 0.18
        h = 0.14 if m != "White" else 0.22
        p.box(m, (x, 0.035, z), (w, 0.002, h), rot=Matrix.Rotation(math.radians(ang), 3, 'Y'))
        p.cyl("PinRed", (x, 0.036, z + h / 2 - 0.02), 0.01, 0.012, segs=6, axis=(0, 1, 0))
    return p

def traffic_cone():
    p = Piece("TrafficCone")
    p.box("Dark", (0, 0, 0.012), (0.36, 0.36, 0.024), r=0.03, seg=2)
    p.cyl("ConeOrange", (0, 0, 0.024), 0.14, 0.5, segs=12, r2=0.03)
    for z0, r0 in ((0.2, 0.0985), (0.33, 0.0705)):                    # reflective bands
        p.cyl("ClothWhite", (0, 0, z0), r0 + 0.004, 0.06, segs=12, r2=r0 - 0.013)
    return p

def football():
    p = Piece("Football")                           # origin at its centre (0.11 radius)
    bm, before = p.bm, set(p.bm.faces)
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.11)
    faces = list(set(bm.faces) - before)
    p._tag(before, "ClothWhite")
    dark = p._mi("Dark")
    for f in faces:                                 # a sprinkling of dark patches
        c = f.calc_center_median().normalized()
        if max(abs(c.x), abs(c.y), abs(c.z)) > 0.82 or abs(c.x * c.y * c.z) > 0.17: f.material_index = dark
    return p


# ---------- Flat upgrades (bought on GigGrabber) ----------

def comfy_couch():
    p = Piece("ComfyCouch")                         # replaces Couch: same 2.3 x 0.9 footprint
    p.box("Velvet", (0, 0.02, 0.25), (2.26, 0.86, 0.22), r=0.05, seg=3)         # base, 0.14..0.36
    for x in (-1.0, 1.0):
        for y in (-0.33, 0.35):
            p.cyl("Brass", (x, y, 0), 0.022, 0.14, segs=10, r2=0.03)
    for s in (-1, 1):                               # rolled arms
        p.box("Velvet", (s * 1.03, 0.02, 0.42), (0.2, 0.86, 0.36), r=0.06, seg=3)
        p.cyl("Velvet", (s * 1.03, -0.42, 0.62), 0.12, 0.88, segs=14, axis=(0, 1, 0))
    p.box("Velvet", (0, -0.35, 0.6), (2.0, 0.18, 0.56), r=0.07, seg=3)          # back up to 0.88
    for i in range(3):                              # three plump seat and back cushions
        x = (i - 1) * 0.64
        p.box("VelvetLight", (x, 0.07, 0.43), (0.62, 0.72, 0.15), r=0.06, seg=3)
        p.box("VelvetLight", (x, -0.2, 0.68), (0.6, 0.16, 0.38), r=0.07, seg=3, rot=Rx(-12))
    p.box("Mustard", (-0.72, -0.08, 0.6), (0.36, 0.12, 0.34), r=0.07, seg=3, rot=Rx(-18) @ Rz(12))   # throw pillows
    p.box("ClothPink", (0.74, -0.08, 0.6), (0.34, 0.12, 0.32), r=0.07, seg=3, rot=Rx(-18) @ Rz(-10))
    return p

def bed():
    p = Piece("Bed")                                # replaces Mattress: 1.5 x 2.1, head at -y
    p.box("WoodLight", (0, 0.02, 0.2), (1.5, 2.08, 0.2), r=0.025, seg=2)       # frame, 0.1..0.3
    for x in (-0.7, 0.7):
        for y in (-0.98, 1.02):
            p.box("WoodLight", (x, y, 0.06), (0.07, 0.07, 0.12), r=0.01)
    p.box("WoodLight", (0, -1.02, 0.55), (1.56, 0.07, 1.1), r=0.03, seg=2)      # headboard
    p.box("Wood", (0, -0.99, 0.82), (1.36, 0.02, 0.42), r=0.02, seg=2)         # its inset panel
    p.box("Mattress", (0, 0.02, 0.39), (1.4, 1.98, 0.2), r=0.05, seg=2)        # top at 0.49
    for x in (-0.36, 0.36):
        p.box("ClothWhite", (x, -0.78, 0.55), (0.6, 0.34, 0.13), r=0.06, seg=3, rot=Rz(x * 8))
    p.box("Duvet", (0, 0.38, 0.52), (1.5, 1.26, 0.08), r=0.035, seg=2)         # duvet, folded back
    p.box("Duvet", (0, -0.24, 0.56), (1.48, 0.12, 0.09), r=0.04, seg=2)        # the fold
    p.box("Blanket", (0, 0.86, 0.565), (1.52, 0.3, 0.012), r=0.004)            # throw across the foot
    return p

def live_plant():
    p = Piece("LivePlant")                          # replaces DeadPlant: same pot
    p.cyl("Terracotta", (0, 0, 0), 0.13, 0.32, segs=12, r2=0.17)
    p.cyl("Terracotta", (0, 0, 0.3), 0.19, 0.06, segs=12)
    p.cyl("Soil", (0, 0, 0.33), 0.16, 0.02, segs=12)
    for i in range(9):                              # big leaves on arching stems
        ang = i * 40 + (i % 2) * 15
        d = Vector((math.cos(math.radians(ang)), math.sin(math.radians(ang)), 0))
        top = 0.75 + (i % 3) * 0.17
        reach = 0.22 + (i % 4) * 0.05
        stem = [Vector((0, 0, 0.34)), d * reach * 0.3 + Vector((0, 0, top * 0.75)), d * reach * 0.8 + Vector((0, 0, top))]
        p.tube("LeafDark", stem, [0.012, 0.01, 0.008], segs=5)
        tip = d * (reach + 0.3) + Vector((0, 0, top - 0.12))
        leaf = [stem[-1], stem[-1].lerp(tip, 0.35) + Vector((0, 0, 0.04)), stem[-1].lerp(tip, 0.75), tip]
        p.tube("Leaf" if i % 2 else "LeafDark", leaf, [0.03, 0.12, 0.1, 0.01], segs=8, flat=0.12)
    return p

def tv():
    p = Piece("TV")                                 # media unit with a big telly on it
    p.box("Wood", (0, 0, 0.24), (1.5, 0.42, 0.4), r=0.02, seg=2)               # 0.04..0.44
    for x in (-0.66, 0.66):
        for y in (-0.16, 0.16):
            p.cyl("Dark", (x, y, 0), 0.02, 0.04, segs=8)
    p.box("Dark", (0, 0.2, 0.24), (1.36, 0.02, 0.26), r=0.01)                  # open shelf, front
    p.box("White", (-0.32, 0.12, 0.17), (0.36, 0.22, 0.07), r=0.012)          # games console
    p.box("Dark", (0.34, 0.1, 0.15), (0.4, 0.24, 0.04), r=0.01)               # a stack of games
    p.box("CanRed", (0.34, 0.1, 0.19), (0.38, 0.22, 0.04), r=0.01, rot=Rz(4))
    p.box("Dark", (0, -0.02, 0.46), (0.36, 0.22, 0.03), r=0.01)               # TV foot
    p.box("Dark", (0, -0.04, 0.6), (0.08, 0.04, 0.26), r=0.01)
    p.box("Dark", (0, -0.02, 1.0), (1.32, 0.06, 0.78), r=0.02, seg=2)         # TV, 0.61..1.39
    before = set(p.bm.faces)                        # screen: a single quad facing +y, kept as made
    p.quad("TvScreen", [(-0.62, 0.0105, 0.65), (-0.62, 0.0105, 1.35), (0.62, 0.0105, 1.35), (0.62, 0.0105, 0.65)])
    p.inside |= set(p.bm.faces) - before
    p.box("Dark", (0.5, 0.15, 0.465), (0.14, 0.08, 0.035), r=0.012, rot=Rz(20))  # controller
    return p

def fish_tank():
    p = Piece("FishTank")                           # 1.0 x 0.42 stand and tank; water is see-through
    p.box("Dark", (0, 0, 0.36), (1.0, 0.42, 0.72), r=0.02, seg=2)             # stand, top at 0.72
    p.box("Metal", (0, 0.212, 0.36), (0.9, 0.006, 0.6), r=0.004)              # cabinet door
    p.box("Gravel", (0, 0, 0.75), (0.94, 0.36, 0.06))                         # gravel bed
    p.box("Water", (0, 0, 1.0), (0.94, 0.36, 0.44))                           # water, up to 1.22
    for x in (-0.48, 0.48):                         # dark frame edges
        for y in (-0.19, 0.19):
            p.box("Dark", (x, y, 0.99), (0.025, 0.025, 0.54))
    for z in (0.725, 1.255):
        for y in (-0.19, 0.19):
            p.box("Dark", (0, y, z), (0.985, 0.025, 0.025))
    p.box("Dark", (0, 0, 1.28), (1.0, 0.42, 0.04), r=0.01)                    # lid
    for i, (x, h) in enumerate(((-0.35, 0.3), (-0.25, 0.22), (0.3, 0.34), (0.38, 0.24), (0.05, 0.16))):
        p.tube("Leaf", [(x, -0.08 + i * 0.03, 0.78), (x + 0.03, -0.06, 0.78 + h * 0.5), (x - 0.02, -0.05, 0.78 + h)],
               [0.02, 0.016, 0.006], segs=5, flat=0.4)
    p.ball("Metal", (0.15, 0.04, 0.8), 0.07, scale=(1.3, 1, 0.8))             # rocks
    p.ball("Metal", (-0.05, 0.08, 0.79), 0.05, scale=(1.2, 1, 0.7))
    p.box("Terracotta", (-0.2, 0.05, 0.84), (0.12, 0.12, 0.14))               # tiny castle
    for x in (-0.24, -0.16):
        p.box("Terracotta", (x, 0.05, 0.93), (0.035, 0.12, 0.04))
    return p

def fish():
    p = Piece("Fish")                               # origin at its middle, swimming along +y
    p.ball("FishOrange", (0, 0, 0), 0.03, scale=(0.55, 1.2, 0.9))
    p.box("FishOrange", (0, -0.05, 0), (0.006, 0.03, 0.045), rot=Rx(0))        # tail
    p.ball("Dark", (0.014, 0.018, 0.008), 0.006)
    p.ball("Dark", (-0.014, 0.018, 0.008), 0.006)
    return p

def neon_sign():
    p = Piece("NeonSign")                           # wall piece: back on the wall, origin at the bottom
    p.box("Dark", (0, -0.01, 0.32), (0.66, 0.02, 0.64), r=0.03, seg=2)        # board, standing off the wall
    for x in (-0.25, 0.25):
        for z in (0.07, 0.57):
            p.cyl("Chrome", (x, -0.02, z), 0.012, 0.03, segs=8, axis=(0, 1, 0))
    y = 0.025                                       # a pizza slice in pink neon, pepperoni in yellow
    tip, l, r = Vector((0, y, 0.1)), Vector((-0.24, y, 0.5)), Vector((0.24, y, 0.5))
    crust = [l + Vector((0.0, 0, 0.0)), Vector((-0.12, y, 0.56)), Vector((0.12, y, 0.56)), r]
    p.tube("Neon", [tip, l], [0.012, 0.012], segs=6)
    p.tube("Neon", [tip, r], [0.012, 0.012], segs=6)
    p.tube("Neon", crust, [0.013] * 4, segs=6)
    for cx, cz in ((-0.07, 0.4), (0.08, 0.36), (0.0, 0.24)):
        ring = [Vector((cx + 0.045 * math.cos(t), y, cz + 0.045 * math.sin(t))) for t in
                [2 * math.pi * k / 10 for k in range(11)]]
        p.tube("NeonYellow", ring, [0.009] * 11, segs=5)
    return p


builders = [desk, monitor, keyboard, mouse, mug, desk_lamp, office_chair, couch, coffee_table,
            kitchen_counter, kitchen_wall_unit, microwave, fridge, mattress, floor_lamp, dead_plant, pendant_lamp,
            rug, pizza_box, pizza_stack, can, sneaker, laundry_pile, wall_clock, corkboard, traffic_cone, football,
            comfy_couch, bed, live_plant, tv, fish_tank, fish, neon_sign]
for i, b in enumerate(builders):
    put(b(), (i % 6) * 3.0, -(i // 6) * 3.0)
RESULT = {"made": made}
