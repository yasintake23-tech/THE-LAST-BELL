using System;
using System.Collections.Generic;
using System.IO;
using TheLastBell.Cinematics;
using TheLastBell.Player;
using UnityEditor;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        [Serializable] private class AcademyGlyphFile { public AcademyGlyph[] glyphs; }
        [Serializable] private class AcademyGlyph { public string letter; public Vector3[] vertices; public int[] triangles; }

        private static void BuildAcademyArrival(Dictionary<string, Material> mats, Transform exterior, TransitArt models)
        {
            var root = CreateGroup("Academy_Arrival", exterior).transform;
            var perimeter = exterior.Find("Opening_Opaque_Perimeter");
            var shell = mats["Concrete"];
            var metal = mats["RustedMetal"];
            var dark = mats["PanelDark"];
            var steel = mats["PanelSteel"];
            var road = AssetDatabase.LoadAssetAtPath<Material>(MAT_DIR+"/Opening_Wet_Asphalt.mat");
            var verge=Tiled("Academy_Approach_Verge",mats["Grass"],new Vector2(19f,14f),new Color(.53f,.55f,.48f));
            var paving=Tiled("Academy_Approach_Paving",mats["Cobble"],new Vector2(2.15f,15.5f),new Color(.65f,.65f,.65f));
            BuildDetail("Academy_Approach_Foundation",root,new Vector3(0,-.155f,-36.6f),new Vector3(31.5f,.26f,23.5f),verge,true);
            BuildDetail("Academy_Approach_Road",root,new Vector3(0,-.13f,-36.6f),new Vector3(8.65f,.25f,23.5f),road,true);
            var paint=CreateSimpleStandardMat("Academy_Worn_Road_Marking",new Color(.58f,.57f,.49f),.05f,.42f);
            for(int i=0;i<6;i++)
                BuildDetail("Worn_Lane_Marking",root,new Vector3(-1.65f,.004f,-46.2f+i*3.4f),new Vector3(.11f,.012f,1.6f),paint);
            for (int side=-1;side<=1;side+=2)
            {
                // Real ground and elevated paved sidewalks, retaining walls, and rain-darkened raised kerbs.
                BuildDetail("Paved_Walkway",root,new Vector3(side*6.12f,-.02f,-36.6f),new Vector3(3.3f,.16f,23.5f),paving,true);
                BuildDetail("Kerb",root,new Vector3(side*4.44f,.06f,-36.6f),new Vector3(.19f,.20f,23.5f),shell,true);
                BuildDetail("Approach_Retaining_Wall",root,new Vector3(side*15.35f,1.05f,-36.6f),new Vector3(.65f,2.1f,23.5f),shell,true);
                BuildDetail("Retaining_Stone_Capping",root,new Vector3(side*15.35f,2.14f,-36.6f),new Vector3(.88f,.14f,23.5f),shell);
                for (int i=0;i<6;i++)
                {
                    float z=-27f-i*3.75f;
                    BuildDetail("Retaining_Buttress",root,new Vector3(side*14.98f,.98f,z),new Vector3(.45f,1.96f,.6f),shell,true);
                    BuildDetail("Retaining_Buttress_Cap",root,new Vector3(side*14.98f,2.02f,z),new Vector3(.65f,.15f,.78f),shell);
                }
                // Broad, articulated masonry portal on either side of the eight-metre clear opening.
                BuildDetail("Portal_Pier",root,new Vector3(side*4.95f,2.6f,-25.05f),new Vector3(1.35f,5.2f,1.25f),shell,true);
                BuildDetail("Portal_Plinth",root,new Vector3(side*4.95f,.22f,-25.05f),new Vector3(1.65f,.44f,1.55f),shell);
                BuildDetail("Portal_Cornice",root,new Vector3(side*4.95f,5.22f,-25.05f),new Vector3(1.72f,.3f,1.55f),shell);
                BuildDetail("Outer_Sign_Pier",root,new Vector3(side*12.55f,2.48f,-25.05f),new Vector3(1.04f,4.96f,1.04f),shell,true);
                BuildDetail("Outer_Cornice",root,new Vector3(side*12.55f,5.05f,-25.05f),new Vector3(1.28f,.3f,1.27f),shell);
                // Reuse the already licensed courtyard props as intentional verge dressing.
                models.Place("shrub_02",root,new Vector3(side*13.2f,.01f,-31.5f),side*23f,false,size:1.25f);
                models.Place("shrub_03",root,new Vector3(side*13.9f,.01f,-41.4f),side*64f,false,size:.85f);
                models.Place("dry_branches_medium_01",root,new Vector3(side*14.5f,.01f,-37.0f),side*31f,false,size:1.0f);
                models.Place("wet_leaf_litter",root,new Vector3(side*7.9f,.015f,-29.0f),side*12f,false,size:.70f);
                for(int course=1;course<6;course++)
                    BuildDetail("Pier_Masonry_Joint",root,new Vector3(side*4.95f,course*.78f,-25.69f),new Vector3(1.36f,.035f,.025f),dark);
            }
            // Extend the actual scene beyond the perimeter: no camera-only horizon or empty void at handoff.
            var backdrop=CreateGroup("Academy_Persistent_Landscape",root).transform;
            var distantGround=Tiled("Academy_Distant_Loam",mats["Grass"],new Vector2(50,36),new Color(.50f,.53f,.46f));
            BuildDetail("Landscape_Foundation",backdrop,new Vector3(0,-.66f,-51f),new Vector3(126f,1.1f,100f),distantGround);
            var farRoad=Tiled("Academy_Distant_Road",mats["Concrete"],new Vector2(5,28),new Color(.26f,.27f,.28f));
            BuildDetail("Road_Continuation",backdrop,new Vector3(0,-.09f,-63.2f),new Vector3(8.65f,.14f,30f),farRoad);
            var roof=CreateSimpleStandardMat("Academy_Distant_Roof",new Color(.23f,.18f,.16f),0,.18f);
            var panes=CreateSimpleStandardMat("Academy_Distant_Glass",new Color(.16f,.19f,.22f),.08f,.28f);
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<4;i++)
                {
                    float x=side*(21f+(i%2)*12f),z=-39f-i*12.6f, height=4.3f+(i%3)*1.5f;
                    var house=CreateGroup("Distant_House_"+side+"_"+i,backdrop).transform;
                    house.localPosition=new Vector3(x,0,z);
                    BuildDetail("Masonry",house,new Vector3(0,height*.5f,0),new Vector3(8f,height,6.8f),shell);
                    BuildDetail("Roof_Coping",house,new Vector3(0,height+.16f,0),new Vector3(8.5f,.32f,7.3f),roof);
                    for(int row=0;row<2;row++) for(int j=0;j<3;j++)
                        BuildDetail("Recessed_Window",house,new Vector3(-2.55f+j*2.55f,1.2f+row*2.35f,side*3.44f),
                            new Vector3(1.25f,1.35f,.08f),panes);
                    for(int j=0;j<2;j++)
                        models.Place(j==0?"shrub_02":"shrub_03",backdrop,new Vector3(side*(17.5f+j*3.2f),-.10f,z+3.7f),i*43+j*87,false,size:2.1f+j*.55f);
                }
            // Hidden collision at the far end only, not across the playable gate.
            AddWallBlocker(root,"Approach_End_Boundary",new Vector3(0,1.55f,-48.25f),new Vector3(31.5f,3.1f,.25f));

            var gate = new Transform[2];
            for (int n=0;n<2;n++)
            {
                int side=n==0?-1:1;
                var leaf = CreateGroup("Academy_Gate_Leaf_"+(n==0?"L":"R"),perimeter).transform;
                leaf.localPosition=new Vector3(side*2.12f,0,-24.68f);
                gate[n]=leaf;
                for (int i=0;i<19;i++)
                {
                    float x=-2.02f+i*.224f;
                    BuildDetail("Forged_Picket",leaf,new Vector3(x,1.65f,0),new Vector3(.065f,3.25f,.10f),metal);
                    var tip=BuildDetail("Picket_Diamond",leaf,new Vector3(x,3.31f,0),new Vector3(.15f,.15f,.11f),steel);
                    tip.transform.localRotation=Quaternion.Euler(0,0,45f);
                }
                foreach(float y in new[]{.21f,1.20f,2.77f})
                    BuildDetail("Gate_Cross_Rail",leaf,new Vector3(0,y,0),new Vector3(4.19f,.16f,.16f),steel);
                BuildDetail("Gate_Center_Reinforcement",leaf,new Vector3(0,.53f,0),new Vector3(4.19f,.50f,.11f),metal);
                var cross=BuildDetail("Gate_Diagonal_Brace",leaf,new Vector3(0,1.64f,.025f),new Vector3(4.94f,.12f,.12f),steel);
                cross.transform.localRotation=Quaternion.Euler(0,0,side*35f);
                var blocker=leaf.gameObject.AddComponent<BoxCollider>();
                blocker.center=new Vector3(0,1.68f,0); blocker.size=new Vector3(4.24f,3.36f,.22f);
                foreach(var t in leaf.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            }

            // Each character is an independent beveled, extruded mesh, not a font billboard.
            BuildDetail("Portal_Weathered_Lintel",root,new Vector3(0,5.37f,-25.06f),new Vector3(27.4f,1.04f,1.08f),shell,true);
            BuildDetail("Letter_Mounting_Rail",root,new Vector3(0,5.85f,-25.68f),new Vector3(26.3f,.18f,.18f),metal);
            var catalog = JsonUtility.FromJson<AcademyGlyphFile>(File.ReadAllText(Path.Combine(Application.dataPath,"..","Tools","Cinematics","academy_glyphs.json")));
            var glyphMeshes = new Dictionary<string,Mesh>();
            foreach(var glyph in catalog.glyphs)
            {
                string path=MAT_DIR+"/Academy_Glyph_"+((int)glyph.letter[0]).ToString()+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null) { mesh=new Mesh(); AssetDatabase.CreateAsset(mesh,path); }
                mesh.Clear(); mesh.name="Extruded "+glyph.letter; mesh.vertices=glyph.vertices; mesh.triangles=glyph.triangles;
                // Stable planar texture coordinates, with bevel and sides retained by the generated geometry.
                var uv=new Vector2[glyph.vertices.Length];
                for(int i=0;i<uv.Length;i++) uv[i]=new Vector2(glyph.vertices[i].x+.5f,glyph.vertices[i].y);
                mesh.uv=uv; mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh);
                glyphMeshes.Add(glyph.letter,mesh);
            }
            const string title="HARPUT AKADEMİ";
            for(int i=0;i<title.Length;i++)
            {
                string letter=title[i].ToString(); if(letter==" ") continue;
                float x=(i-(title.Length-1)*.5f)*1.96f;
                if(i==4 || i==title.Length-1)
                {
                    BuildDetail("Broken_Mount_"+i,root,new Vector3(x,5.94f,-25.81f),new Vector3(.30f,.20f,.18f),metal);
                    BuildDetail("Sheared_Fastener_"+i,root,new Vector3(x,6.10f,-25.83f),new Vector3(.075f,.075f,.14f),steel);
                    var fallen=PlaceAcademyGlyph(root,"Fallen_"+letter,glyphMeshes[letter],metal,
                        new Vector3(i==4? -1.02f:1.02f,.18f,i==4?-41.3f:-37.8f),Quaternion.Euler(90,0,i==4?16:-23),1.86f);
                    // Place lowest physical vertex on the wet road, and keep the letters drive-over rather than invisible blockers.
                    var bounds=fallen.GetComponent<MeshRenderer>().bounds;
                    fallen.transform.position+=new Vector3(fallen.transform.position.x-bounds.center.x,
                        .013f-bounds.min.y,fallen.transform.position.z-bounds.center.z);
                    continue;
                }
                PlaceAcademyGlyph(root,"Mounted_Glyph_"+i+"_"+letter,glyphMeshes[letter],metal,
                    new Vector3(x,5.86f,-25.80f),Quaternion.identity,1.86f);
                BuildDetail("Letter_Mount_"+i,root,new Vector3(x,5.89f,-25.74f),new Vector3(.16f,.16f,.15f),steel);
            }

            var panel=CreateGroup("Academy_Cable_Panel",root).transform;
            panel.localPosition=new Vector3(6.24f,1.42f,-25.82f);
            BuildDetail("Steel_Backplate",panel,new Vector3(0,0,.05f),new Vector3(.98f,.83f,.14f),metal);
            BuildDetail("Recessed_Insulated_Board",panel,new Vector3(0,0,-.04f),new Vector3(.86f,.70f,.045f),dark);
            var panelHit=panel.gameObject.AddComponent<BoxCollider>();
            panelHit.size=new Vector3(1.0f,.85f,.22f);
            for(int side=-1;side<=1;side+=2)
                BuildDetail("Panel_Frame",panel,new Vector3(side*.46f,0,-.035f),new Vector3(.075f,.89f,.16f),steel);
            BuildDetail("Panel_Conduit",root,new Vector3(6.24f,2.63f,-25.79f),new Vector3(.12f,1.6f,.115f),metal);
            var plugs=new Transform[3]; var sockets=new Transform[3]; var wireAnchors=new Transform[3]; var wires=new LineRenderer[3];
            Color[] colors={new Color(.53f,.12f,.09f),new Color(.68f,.49f,.16f),new Color(.19f,.39f,.51f)};
            for(int i=0;i<3;i++)
            {
                float y=(1-i)*.21f;
                var colorMat=LoadOrCreateStandardMat(MAT_DIR+"/Academy_Wire_"+i+".mat");
                colorMat.color=colors[i]; colorMat.SetFloat("_Glossiness",.36f); EditorUtility.SetDirty(colorMat);
                wireAnchors[i]=CreateGroup("Cable_Anchor_"+i,panel).transform; wireAnchors[i].localPosition=new Vector3(-.39f,y,-.13f);
                plugs[i]=CreateGroup("Handheld_Plug_"+i,panel).transform; plugs[i].localPosition=new Vector3(-.17f,y,-.22f); plugs[i].localRotation=Quaternion.Euler(0,0,-90f);
                AcademyCylinder("Insulated_Plug",plugs[i],Vector3.zero,new Vector3(.048f,.065f,.048f),colorMat);
                AcademyCylinder("Metal_Contact",plugs[i],new Vector3(0,.075f,0),new Vector3(.023f,.03f,.023f),steel);
                sockets[i]=CreateGroup("Matching_Socket_"+i,panel).transform; sockets[i].localPosition=new Vector3(.28f,y,-.14f); sockets[i].localRotation=Quaternion.Euler(0,0,-90f);
                AcademyCylinder("Socket_Insulator",sockets[i],new Vector3(0,.073f,.03f),new Vector3(.08f,.028f,.08f),colorMat);
                AcademyCylinder("Socket_Metal",sockets[i],new Vector3(0,.05f,0),new Vector3(.043f,.016f,.043f),steel);
                // Raised tactile sequence marks: one yellow, two blue, three red.
                int marks=i==0?3:i==1?1:2;
                for(int n=0;n<marks;n++)
                    BuildDetail("Sequence_Mark_"+i+"_"+n,panel,new Vector3(.36f+n*.027f,y+.065f,-.115f),
                        new Vector3(.013f,.033f,.018f),steel);
                var wire=CreateGroup("Flexible_Cable_"+i,panel).AddComponent<LineRenderer>();
                wire.useWorldSpace=true; wire.positionCount=13; wire.startWidth=wire.endWidth=.026f;
                wire.numCapVertices=3; wire.numCornerVertices=3; wire.sharedMaterial=colorMat; wires[i]=wire;
                for(int j=0;j<13;j++) { float t=j/12f; wire.SetPosition(j,Vector3.Lerp(wireAnchors[i].position,plugs[i].position,t)+Vector3.back*(Mathf.Sin(t*Mathf.PI)*.12f)); }
            }
            var sedan=exterior.Find("Protagonist_ArrivedSedan").transform;
            foreach(var t in sedan.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            int layer=LayerMask.NameToLayer(OpeningWetReflection.ReflectableLayer);
            if(layer>=0)
            {
                foreach(var leaf in gate)
                    foreach(var render in leaf.GetComponentsInChildren<MeshRenderer>()) render.gameObject.layer=layer;
                foreach(var render in root.GetComponentsInChildren<MeshRenderer>())
                    if(render.name.StartsWith("Portal_",StringComparison.Ordinal) || render.name.StartsWith("Mounted_Glyph_",StringComparison.Ordinal) ||
                       render.name.StartsWith("Fallen_",StringComparison.Ordinal)) render.gameObject.layer=layer;
            }
            var director=root.gameObject.AddComponent<AcademyArrivalDirector>();
            director.Configure(sedan,gate,panel,plugs,sockets,wireAnchors,wires);
            panel.gameObject.AddComponent<AcademyArrivalPanel>().Configure(director);
        }

        private static GameObject PlaceAcademyGlyph(Transform parent,string name,Mesh mesh,Material mat,Vector3 pos,Quaternion rot,float scale)
        {
            var go=CreateGroup(name,parent); go.transform.localPosition=pos; go.transform.localRotation=rot; go.transform.localScale=Vector3.one*scale;
            go.AddComponent<MeshFilter>().sharedMesh=mesh; go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }

        private static void AcademyCylinder(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name=name; go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
    }
}
