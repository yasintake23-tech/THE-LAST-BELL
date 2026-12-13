using UnityEngine;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string MetroDressingPath = "Assets/Environment/External/MetroDressing/";

        private static void DressMetroControl(TransitArt dressing, Transform room, float controlDesk, float offlineDesk)
        {
            dressing.Place("painted_wooden_cabinet_02", room, new Vector3(3.10f,0,-2.72f), -90f, solid:true, size:1.34f);
            dressing.Place("metal_stool_01", room, new Vector3(-2.86f,0,-5.42f), 0f, solid:true, size:.80f);
            dressing.Place("metal_stool_03", room, new Vector3(2.08f,0,-6.12f), -19f, solid:true, size:.81f);
            var sideTable = dressing.Place("industrial_coffee_table", room, new Vector3(-3.32f,0,-7.80f), solid:true, size:.72f);
            float sideTop = sideTable.localPosition.y + BoundsIn(sideTable).max.y;
            dressing.Place("cassette_player", room, new Vector3(-3.27f,sideTop,-7.79f), 11f, size:.237f);
            dressing.Place("stationery_supplies", room, new Vector3(-2.46f,controlDesk,-6.67f), 3f, size:.28f);
            dressing.Place("vintage_stapler", room, new Vector3(2.77f,offlineDesk,-7.02f), -13f, size:.208f);
        }

        private static void DressMetroEnergy(TransitArt dressing, Transform room)
        {
            dressing.Place("steel_frame_shelves_03", room, new Vector3(2.91f,0,-8.45f), 180f, solid:true, size:2.08f);
            dressing.Place("metal_jerrycan", room, new Vector3(-3.46f,0,-5.65f), -15f, size:.455f);
            dressing.Place("plastic_jerrycan", room, new Vector3(-3.49f,0,-6.28f), 26f, size:.34f);
            dressing.Place("plastic_container", room, new Vector3(3.31f,0,-5.45f), 90f, solid:true, size:.80f);
            dressing.Place("old_gas_mask", room, new Vector3(-3.20f,0,-7.93f), 90f, size:.28f);
            dressing.Place("rubber_boots", room, new Vector3(-3.54f,0,-7.55f), 42f, size:.373f);
            var supply = dressing.Place("modular_pipes", room, new Vector3(-3.73f,2.71f,-9.58f), size:2f);
            supply.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static void DressMetroDistribution(TransitArt dressing, Transform room)
        {
            float sortingTop = DeskTop(room, new Vector3(2.79f,0,-6.72f), 1.76f);
            PlaceFlatTool("combination_wrench",new Vector3(2.64f,sortingTop,-6.82f),-61f,.26f);
            PlaceFlatTool("tongue_groove_pliers",new Vector3(3.05f,sortingTop,-6.67f),14f,.22f);
            // Choose the broad resting face, then seat the transformed mesh on the desk.
            void PlaceFlatTool(string id,Vector3 at,float yaw,float size)
            {
                var tool=dressing.Place(id,room,at,yaw,size:size);
                Quaternion heading=Quaternion.Euler(0,yaw,0);
                Quaternion best=heading;
                float smallest=float.PositiveInfinity;
                foreach (var tilt in new[] {Quaternion.identity,Quaternion.Euler(90,0,0),Quaternion.Euler(0,0,90)})
                {
                    tool.localRotation=heading*tilt;
                    float height=MetroBoundsInFrame(tool,room).size.y;
                    if(height<smallest){smallest=height;best=tool.localRotation;}
                }
                tool.localRotation=best;
                Bounds fit=MetroBoundsInFrame(tool,room);
                tool.localPosition+=new Vector3(at.x-fit.center.x,at.y-fit.min.y+.002f,at.z-fit.center.z);
            }
            dressing.Place("old_military_crate", room, new Vector3(4.13f,0,-4.48f), 90f, solid:true, size:.71f);
        }

        private static void DressMetroRoute(TransitArt dressing, Transform room)
        {
            dressing.Place("metal_stool_03", room, new Vector3(-2.18f,0,-5.36f), 8f, solid:true, size:.81f);
            dressing.Place("painted_wooden_cabinet_02",room,new Vector3(3.10f,0,-3.05f),-90f,solid:true,size:1.34f);
            var crate = dressing.Place("wooden_military_crate", room, new Vector3(-3.14f,0,-4.18f), 90f, solid:true, size:1.03f);
            // Measured authored footprint: the old torch was on the floor beside
            // the crate, not on its lid. Keep it clear of the live route controls.
            Bounds lid = MetroBoundsInFrame(crate, room);
            Vector3 torchAt = new Vector3(lid.center.x, lid.max.y + .003f, lid.center.z);
            var signalTorch = dressing.Place("signal_flashlight", room, torchAt, -21f, size:.15f);
            RestFlatOnSurface(signalTorch, room, torchAt, -21f);
        }

        private static void DressMetroService(TransitArt dressing, Transform sector, float corridorX, float endZ)
        {
            // Keep the narrow service walkway clear of unsupported cleaning props.
            dressing.Place("trashbag", sector, new Vector3(corridorX-1.02f,0,57.26f), 12f, size:.53f);
            dressing.Place("modular_pipes_plastic_01", sector, new Vector3(corridorX-1.40f,2.16f,63.70f), 90f, size:.82f);
            dressing.Place("modular_metal_gutter", sector, new Vector3(corridorX-1.36f,2.32f,87.0f), 0f, size:1f);
            var housing = dressing.Place("security_light", sector, new Vector3(corridorX-1.48f,2.63f,67.22f), 90f, size:.40f);
            var safetyLight = CreateFinaleLight(housing, "Service_Security_Practical", new Vector3(0,.19f,.08f),
                new Color(.92f,.81f,.62f), .95f, 3.8f);
            AimPracticalAtFloor(safetyLight, 64f, 39f);
            safetyLight.shadows = LightShadows.None;

            // Heavy equipment lives at the observation room's rear wall, beyond the narrow service aisle.
            float benchTop = DeskTop(sector, new Vector3(-3.92f,0,endZ+1.66f), 1.92f);
            dressing.Place("old_drill_press", sector, new Vector3(-7.38f,0,endZ+1.78f), 4f, solid:true, size:1.05f);
            dressing.Place("steel_frame_shelves_03", sector, new Vector3(-10.15f,0,endZ+1.87f), 180f, solid:true, size:1.92f);
            dressing.Place("Drill_01", sector, new Vector3(-4.47f,benchTop,endZ+1.66f), -24f, size:.185f);
            Vector3 sawAt = new Vector3(-4.05f,benchTop+.003f,endZ+1.61f);
            var saw = dressing.Place("rusted_hacksaw", sector, sawAt, 18f, size:.497f);
            RestFlatOnSurface(saw, sector, sawAt, 18f);
            dressing.Place("lubricant_spray", sector, new Vector3(-3.74f,benchTop,endZ+1.87f), 0f, size:.165f);
            dressing.Place("oil_tin", sector, new Vector3(-3.51f,benchTop,endZ+1.86f), 6f, size:.205f);
            dressing.Place("spray_paint_bottles", sector, new Vector3(-3.30f,benchTop,endZ+1.81f), -13f, size:.229f);
            dressing.Place("crowbar_01", sector, new Vector3(-6.67f,0,endZ+2.11f), 97f, size:.555f);
        }

        // Only for portable hand tools with a safe broad resting side.
        // Compute the actual bottom after rotation, not the model's pivot.
        private static void RestFlatOnSurface(Transform obj, Transform frame, Vector3 at, float yaw)
        {
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            Quaternion best = heading;
            float smallest = float.PositiveInfinity;
            foreach (var tilt in new[] { Quaternion.identity, Quaternion.Euler(90f,0f,0f), Quaternion.Euler(0f,0f,90f) })
            {
                obj.localRotation = heading * tilt;
                float height = MetroBoundsInFrame(obj, frame).size.y;
                if (height < smallest) { smallest = height; best = obj.localRotation; }
            }
            obj.localRotation = best;
            Bounds fit = MetroBoundsInFrame(obj, frame);
            obj.localPosition += new Vector3(at.x - fit.center.x, at.y - fit.min.y, at.z - fit.center.z);
        }

        private static Bounds MetroBoundsInFrame(Transform obj,Transform frame)
        {
            Bounds local=BoundsIn(obj);
            Matrix4x4 matrix=frame.worldToLocalMatrix*obj.localToWorldMatrix;
            Vector3 center=matrix.MultiplyPoint3x4(local.center);
            Vector3 x=matrix.MultiplyVector(Vector3.right*local.extents.x);
            Vector3 y=matrix.MultiplyVector(Vector3.up*local.extents.y);
            Vector3 z=matrix.MultiplyVector(Vector3.forward*local.extents.z);
            return new Bounds(center,2f*new Vector3(Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x),
                Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y),Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z)));
        }

        private static void BuildMetroRestrictedFence(TransitArt dressing, Transform station)
        {
            // The original restriction collider spans from the station wall to the solid track-side return.
            const float wall = -15.29f;
            const float trackReturn = 5.09f;
            const int panels = 11;
            float width = (trackReturn - wall) / panels;
            for (int i = 0; i < panels; i++)
            {
                var panel = dressing.Place("modular_chainlink_fence", station,
                    new Vector3(wall+width*(i+.5f),0,58.65f), size:2.37f);
                panel.name = $"Metro_Restricted_Fence_{i + 1:00}";
                // Fill the authored panel bay without changing the post height.
                float importedWidth = BoundsIn(panel).size.x;
                if (importedWidth < .1f) throw new System.InvalidOperationException("Imported Metro fence panel has no width.");
                panel.localScale = new Vector3(width/importedWidth, 1f, 1f);
            }
        }
    }
}
