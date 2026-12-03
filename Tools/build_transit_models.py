"""Author original modular transit meshes. Run: blender -b -t 2 -P Tools/build_transit_models.py."""
import json
import math
from pathlib import Path

import bpy
from mathutils import Vector

DEST = Path.cwd() / "Assets/Environment/Original/Transit"
DEST.mkdir(parents=True, exist_ok=True)
MATERIALS = {k: bpy.data.materials.new(k) for k in
             ("Steel", "Oxide", "Rubber", "Glass", "Enamel", "Signal", "Lens", "Concrete", "Alloy")}
PARTS = []
MANIFEST = []


def finish(obj, tone, edge):
    if edge:
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        bevel = obj.modifiers.new("Manufactured edge", "BEVEL")
        bevel.width = edge
        bevel.segments = 2
        bpy.ops.object.modifier_apply(modifier=bevel.name)
    obj.data.materials.append(MATERIALS[tone])
    PARTS.append(obj)


def box(at, size, tone="Steel", edge=.015):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    obj = bpy.context.object
    obj.scale = size
    finish(obj, tone, edge)


def rod(a, b, diameter, tone="Steel", count=12):
    axis = Vector(b) - Vector(a)
    bpy.ops.mesh.primitive_cylinder_add(vertices=count, radius=diameter / 2,
                                       depth=axis.length, location=(Vector(a) + Vector(b)) / 2)
    obj = bpy.context.object
    obj.rotation_euler = axis.to_track_quat('Z', 'Y').to_euler()
    finish(obj, tone, 0)


def save(name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in PARTS:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = PARTS[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    obj.data.calc_loop_triangles()
    MANIFEST.append({"id": name, "span": round(max(obj.dimensions), 6),
                     "triangles": len(obj.data.loop_triangles)})
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.export_scene.fbx(filepath=str(DEST / (name + ".fbx")), use_selection=True,
                             axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                             use_mesh_modifiers=True, bake_anim=False)
    bpy.data.objects.remove(obj, do_unlink=True)
    PARTS.clear()


def bolts(y, z, x_positions, depth=.027):
    for x in x_positions:
        rod((x, y, z), (x, y - depth, z), .036, "Alloy", 6)


def carriage():
    # Positive Z is height in Blender. The car origin is at railhead.
    box((0,0,1.93),(2.92,15.8,2.35),"Enamel",.14)
    box((0,0,3.11),(2.77,15.67,.40),"Steel",.16)
    box((0,0,.73),(2.7,14.66,.38),"Rubber",.045)
    for sign in (-1,1):
        x = sign * 1.47
        box((x,0,1.2),(.035,15.3,.14),"Oxide",.009)
        for y in (-6.25,-4.25,-2.1,0,2.1,4.25,6.25):
            box((x,y,2.16),(.047,1.46,.70),"Rubber",.085)
            box((sign*1.499,y,2.16),(.022,1.33,.58),"Glass",.07)
            box((sign*1.51,y,2.16),(.012,.042,.56),"Steel",.004)
        for y in (-5.21,-1.03,3.13):
            for d in (-.40,.40):
                box((x,y+d,1.69),(.06,.76,1.88),"Steel",.047)
                box((sign*1.506,y+d,2.08),(.025,.44,.51),"Glass",.023)
                box((sign*1.52,y+d,1.44),(.023,.18,.036),"Alloy",.006)
        for y in (-5.15,-3.58,3.58,5.15):
            rod((sign*.82,y,.365),(sign*1.18,y,.365),.73,"Rubber",24)
            rod((sign*1.15,y,.365),(sign*1.214,y,.365),.46,"Alloy",16)
    for end in (-1,1):
        y = end * 7.91
        box((0,y,2.22),(2.27,.071,.72),"Rubber",.11)
        for side in (-1,1):
            box((side*.57,end*7.954,2.22),(1.03,.021,.56),"Glass",.072)
            rod((side*.94,y,1.38),(side*.94,end*7.995,1.38),.23,"Alloy",20)
            rod((side*.94,end*7.99,1.38),(side*.94,end*8.012,1.38),.16,"Lens",20)
        box((0,end*8.04,.65),(.42,.34,.18),"Oxide",.032)
        box((0,end*7.957,1.82),(.68,.024,.12),"Rubber",.01)
    for i in range(13):
        box((0,-1.3+i*.208,3.34),(1.03,.052,.07),"Oxide",.005)
    save("TR_Railcar")


def rail():
    for x in (-.7175,.7175):
        box((x,0,.124),(.115,6,.027),"Alloy",.005)
        box((x,0,.071),(.046,6,.088),"Steel",.004)
        box((x,0,.014),(.143,6,.029),"Oxide",.004)
    for i in range(10):
        y=-2.7+i*.6
        box((0,y,-.055),(2.44,.24,.13),"Concrete",.026)
        for x in (-.846,-.594,.594,.846):
            box((x,y,.01),(.076,.16,.025),"Rubber",.005)
            rod((x,y,.018),(x,y,.064),.035,"Oxide",8)
    save("TR_RailBay")


def buffer():
    for x in (-.68,.68):
        rod((x,.65,.09),(x,-.18,.72),.16,"Oxide")
        rod((x,-.62,.12),(x,-.18,.72),.16,"Steel")
    box((0,-.20,.70),(1.81,.15,.25),"Enamel",.026)
    for x in (-.54,.54):
        rod((x,-.28,.70),(x,-.46,.70),.26,"Rubber",20)
    save("TR_EndBuffer")


def cabinet(name, w, h, d, controls):
    box((0,0,h/2),(w,d,h),"Steel",.036)
    box((0,-d*.49,h*.51),(w*.93,.065,h*.87),"Enamel",.023)
    for x in (-w*.39,w*.39):
        box((x,-d*.52,h*.75),(.052,.072,h*.195),"Oxide",.006)
    for i in range(6):
        box((0,-d*.535,h*.19+i*.047),(w*.49,.021,.015),"Rubber",.005)
    box((0,-d*.54,h*.65),(w*.58,.032,h*.18),"Rubber",.018)
    if controls:
        for i in range(4):
            rod((w*(i*.12-.18),-d*.56,h*.63),(w*(i*.12-.18),-d*.60,h*.63),.035,"Signal" if i==0 else "Alloy")
        box((0,-d*.58,h*.70),(w*.43,.015,.064),"Glass",.007)
    else:
        bolts(-d*.54,h*.65,(-w*.19,w*.19))
    for x in (-w*.37,w*.37):
        rod((x,0,h),(x,0,h+.12),.058,"Oxide")
    save(name)


def fixture(name, size, cage=False):
    w,l,h=size
    box((0,0,-h/2),(w,l,h),"Oxide",.036)
    box((0,0,-h),(w*.89,l*.89,.043),"Steel",.025)
    extent=w*.28
    for x in (-extent,extent):
        rod((x,-l*.39,-h-.026),(x,l*.39,-h-.026),.05,"Lens",12)
    if cage:
        for y in (-l*.36,-l*.18,0,l*.18,l*.36):
            rod((-w*.4,y,-h-.073),(w*.4,y,-h-.073),.021,"Alloy",8)
    else:
        for i in range(5):
            box((0,(i-2)*l*.15,-h-.043),(w*.82,.024,.041),"Steel",.003)
    box((0,0,.02),(w*.65,l*.54,.043),"Alloy",.009)
    save(name)


def speaker():
    box((0,0,0),(.52,.25,.32),"Oxide",.039)
    box((0,-.138,0),(.44,.028,.25),"Rubber",.023)
    for i in range(7):
        rod((-.18,-.158,(i-3)*.029),(.18,-.158,(i-3)*.029),.015,"Alloy",8)
    for x in (-.22,.22):
        rod((x,.1,0),(x,.22,0),.077,"Steel",12)
    save("TR_PA_Horn")


def signal():
    rod((0,0,0),(0,0,1.97),.115,"Steel")
    box((0,0,.06),(.33,.35,.12),"Oxide")
    box((0,0,1.71),(.31,.24,.59),"Rubber",.058)
    for z in (1.54,1.73,1.92):
        rod((0,-.10,z),(0,-.27,z),.163,"Steel",20)
        rod((0,-.275,z),(0,-.287,z),.103,"Signal" if z==1.92 else "Glass",20)
    save("TR_SignalMast")


def guard(name, mesh):
    w=3.2 if mesh else 3.0
    for x in (-w*.5,0,w*.5):
        rod((x,0,0),(x,0,3.04 if mesh else 1.152),.078,"Oxide")
        box((x,0,.012),(.18,.20,.024),"Steel",.003)
    for z in ((.18,1.49,3.05) if mesh else (.29,.66,1.15)):
        rod((-w*.5,0,z),(w*.5,0,z),.065,"Steel")
    if mesh:
        for i in range(1,31):
            x=-w*.5+i*.10
            rod((x,0,.16),(x,0,3.05),.024,"Steel",6)
        for z in (.57,.97,1.93,2.35,2.75):
            rod((-w*.5,0,z),(w*.5,0,z),.022,"Oxide",6)
    save(name)


def trolley():
    for x in (-.36,.36):
        for y in (-.48,.48):
            rod((x-.045,y,.093),(x+.045,y,.093),.18,"Rubber",16)
            rod((x,y,.11),(x,y,.91),.063,"Oxide")
    for h in (.22,.60,.89):
        box((0,0,h),(.78,1.12,.085),"Steel",.026)
        box((0,0,h+.043),(.705,1.04,.019),"Rubber",.017)
    rod((-.36,.5,.91),(-.36,.57,1.06),.045)
    rod((.36,.5,.91),(.36,.57,1.06),.045)
    rod((-.36,.57,1.06),(.36,.57,1.06),.045,"Rubber")
    save("TR_ServiceTrolley")


def toolbox():
    box((0,0,.16),(.65,.34,.32),"Oxide",.028)
    box((0,0,.32),(.66,.35,.07),"Enamel",.021)
    for x in (-.19,.19):
        box((x,-.189,.24),(.054,.027,.092),"Alloy",.006)
    for x in (-.12,.12):
        rod((x,0,.34),(x,0,.42),.029)
    rod((-.12,0,.419),(.12,0,.419),.037,"Rubber")
    save("TR_TrackToolcase")


def turbine():
    rod((0,.25,0),(0,-.20,0),1.68,"Steel",32)
    rod((0,-.19,0),(0,-.24,0),1.44,"Rubber",32)
    for i in range(8):
        angle=i*math.tau/8
        end=(.64*math.cos(angle),-.252,.64*math.sin(angle))
        rod((0,-.25,0),end,.074,"Alloy")
    rod((0,-.25,0),(0,-.35,0),.33,"Oxide",20)
    for i in range(12):
        angle=i*math.tau/12
        x,z=.75*math.cos(angle),.75*math.sin(angle)
        rod((x,-.22,z),(x,-.27,z),.052,"Oxide",6)
    save("TR_ExtractTurbine")


def duct():
    box((0,0,0),(1.14,1.68,.72),"Steel",.034)
    box((0,-.64,-.44),(1.09,.54,.42),"Oxide",.028)
    for y in (-.77,.07,.77):
        box((0,y,0),(1.22,.067,.79),"Alloy",.008)
    for x in (-.39,.39):
        rod((x,.45,.28),(x,.45,.65),.05,"Oxide")
    save("TR_DuctTee")


def reel():
    rod((-.32,0,.51),(.32,0,.51),.93,"Rubber",28)
    for side in (-1,1):
        x=side*.32
        rod((x,0,.51),(x+side*.062,0,.51),1.02,"Oxide",28)
        rod((x+side*.06,0,.51),(x+side*.12,0,.51),.26,"Alloy",16)
        for i in range(6):
            a=i*math.tau/6
            rod((x+side*.083,math.sin(a)*.32,.51+math.cos(a)*.32),
                (x+side*.106,math.sin(a)*.32,.51+math.cos(a)*.32),.071,"Steel",8)
    save("TR_CableDrum")


def bench():
    for x in (-.87,0,.87):
        box((x,0,.052),(.16,.40,.103),"Oxide",.016)
        rod((x,.09,.087),(x,.09,.71),.067,"Steel")
    for i in range(6):
        box((0,-.23+i*.075,.472),(2.17,.066,.047),"Enamel",.011)
    for z in (.60,.69,.78,.87):
        box((0,.218,z),(2.17,.051,.071),"Enamel",.012)
    save("TR_PlatformBench")


def drain():
    box((0,0,.019),(.38,1.05,.038),"Rubber",.004)
    for i in range(12):
        box((0,-.468+i*.085,.052),(.343,.044,.020),"Oxide",.005)
    for x in (-.181,.181):
        box((x,0,.043),(.029,1.06,.042),"Steel",.004)
    save("TR_DrainGrating")


def actuator():
    rod((-.48,0,0),(.28,0,0),.185,"Steel",20)
    rod((.25,0,0),(.69,0,0),.087,"Alloy",16)
    for x in (-.53,.67):
        box((x,0,0),(.129,.29,.23),"Oxide",.019)
        rod((x,-.16,0),(x,.16,0),.102,"Alloy")
    rod((-.20,0,0),(-.20,0,.23),.052,"Rubber")
    rod((-.20,0,.23),(.19,0,.23),.052,"Rubber")
    save("TR_HatchDrive")


def hanger():
    for x in (-.39,.39):
        rod((x,0,0),(x,0,-.71),.032,"Alloy")
        box((x,0,0),(.16,.11,.043),"Oxide",.005)
    for y in (-.46,.46):
        box((0,y,-.66),(.89,.045,.067),"Steel",.005)
    for i in range(7):
        rod((-.33+i*.11,-.52,-.62),(-.33+i*.11,.52,-.62),.046,"Rubber")
    box((0,0,-.72),(.88,1.02,.043),"Steel",.005)
    save("TR_CableTrayHanger")


def clock():
    rod((0,.06,0),(0,-.10,0),.49,"Oxide",32)
    rod((0,-.103,0),(0,-.115,0),.42,"Concrete",32)
    for i in range(12):
        a=i*math.tau/12
        rod((.167*math.sin(a),-.118,.167*math.cos(a)),
            (.194*math.sin(a),-.118,.194*math.cos(a)),.015,"Rubber",6)
    rod((0,-.13,0),(.098,-.13,-.018),.018,"Rubber",8)
    rod((0,-.133,0),(-.074,-.133,.11),.013,"Oxide",8)
    save("TR_StationClock")


def equipment_case():
    box((0,0,.325),(.94,.74,.65),"Enamel",.048)
    for x in (-.408,.408):
        box((x,0,.343),(.103,.78,.61),"Oxide",.021)
        box((x,-.388,.42),(.093,.048,.16),"Alloy",.01)
        box((x,0,.054),(.105,.79,.097),"Rubber",.011)
    for y in (-.365,.365):
        box((0,y,.573),(.83,.069,.088),"Steel",.011)
    save("TR_TransitCargo")


def telephone():
    box((0,0,0),(.38,.24,.53),"Enamel",.039)
    box((0,-.13,0),(.315,.038,.44),"Rubber",.02)
    rod((-.11,-.165,-.148),(-.11,-.165,.15),.061,"Steel",16)
    for z in (-.144,.146):
        box((-.11,-.177,z),(.104,.079,.076),"Alloy",.014)
    for r in range(4):
        for c in range(3):
            box((.019+c*.036,-.163,.078-r*.035),(.023,.021,.023),"Alloy",.003)
    save("TR_EmergencyPhone")


def waste():
    rod((0,0,.038),(0,0,.66),.53,"Enamel",24)
    rod((0,0,.64),(0,0,.691),.57,"Oxide",24)
    box((0,-.254,.585),(.26,.034,.103),"Rubber",.018)
    for z in (.22,.49):
        rod((0,0,z),(0,0,z+.031),.551,"Steel",24)
    save("TR_ScrapBin")


def extinguisher():
    box((0,0,0),(.47,.29,.68),"Oxide",.03)
    box((0,-.151,0),(.391,.035,.584),"Enamel",.021)
    box((0,-.171,.075),(.21,.019,.257),"Glass",.016)
    box((.152,-.185,-.091),(.041,.035,.127),"Alloy",.007)
    rod((0,-.184,-.20),(0,-.184,-.135),.10,"Signal",18)
    save("TR_FireCabinet")


def switch():
    box((0,0,.075),(1.35,.69,.15),"Oxide",.024)
    for x in (-.51,0,.51):
        box((x,0,.164),(.09,.58,.053),"Alloy",.008)
    rod((-.65,-.18,.18),(.68,-.18,.18),.069,"Steel")
    box((.38,.09,.21),(.38,.28,.19),"Enamel",.025)
    rod((.52,.16,.27),(.66,.16,.27),.038,"Signal")
    save("TR_SwitchMotor")


carriage()
rail()
buffer()
cabinet("TR_TrackJunction", .47, .47, .29, False)
signal()
fixture("TR_IndustrialFlood", (.66,1.25,.13))
fixture("TR_CagedBulkhead", (.31,.57,.12), True)
speaker()
guard("TR_PlatformGuard", False)
guard("TR_SecurityScreen", True)
trolley()
toolbox()
turbine()
duct()
cabinet("TR_Distribution", .86, 1.91, .49, True)
cabinet("TR_TractionControl", 1.17, 1.61, .61, True)
reel()
bench()
drain()
actuator()
hanger()
clock()
equipment_case()
telephone()
waste()
extinguisher()
switch()

# Silhouettes for small screen coverage and the dark tunnel.
for x in (-.7175,.7175):
    box((x,0,.09),(.117,6,.095),"Alloy",0)
for i in range(10):
    box((0,-2.7+i*.60,-.044),(2.44,.23,.108),"Concrete",0)
save("TR_RailBayLow")
box((0,0,1.99),(2.94,16.13,2.53),"Enamel",.11)
box((0,0,3.17),(2.75,15.96,.26),"Steel",.085)
for side in (-1,1):
    for z in (-6.25,-4.25,-2.1,0,2.1,4.25,6.25):
        box((side*1.48,z,2.16),(.03,1.37,.58),"Glass",0)
    for wheel in (-5.15,-3.58,3.58,5.15):
        rod((side*.82,wheel,.365),(side*1.2,wheel,.365),.73,"Rubber",10)
save("TR_RailcarLow")

(DEST / "ModelDimensions.json").write_text(json.dumps({"models": MANIFEST}, indent=2) + "\n")
