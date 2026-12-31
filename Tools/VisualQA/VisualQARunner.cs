using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using TheLastBell.Gameplay;
using TheLastBell.Player;
using TheLastBell.Cinematics;
using TheLastBell.UI;
using TheLastBell.Interaction;

namespace TheLastBell.QA
{
    // Only compiled in a disposable Visual QA checkout. Never shipped in APK.
    public sealed class VisualQARunner : MonoBehaviour
    {
        private string output;
        private readonly List<string> report=new();
        private FirstPersonController player;
        private DeveloperCheatMenu menu;
        private Camera camera;
        private bool failure;
        private int errors;
        private bool video;
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private bool reviewArrival;
        private void Awake()
        {
            reviewArrival=Environment.GetEnvironmentVariable("TLB_QA_STAGE")=="arrival";
            if(reviewArrival)
                MetroCheckpoint.MarkAcademyArrivalPending();
            else
            {
                // The anchor review starts from a completed entrance in memory only.
                // The separate arrival run must still exercise the full cable sequence.
                DeveloperTestSession.Begin();
                HattesProgress.Commit(AcademyArrivalDirector.CompletedFlag);
            }
        }
        // Only the disposable Linux QA player runs this path. Capture actual game
        // frames, including the handoff, without moving the view or gate manually.
        private IEnumerator Arrival()
        {
            Time.captureFramerate=12;
            Screen.SetResolution(960,540,false);
            var end=new WaitForEndOfFrame();
            yield return end;
            player=FindFirstObjectByType<FirstPersonController>();
            var director=FindFirstObjectByType<AcademyArrivalDirector>();
            var panel=FindFirstObjectByType<AcademyArrivalPanel>();
            var intro=FindFirstObjectByType<SeamlessIntroManager>();
            var leaf=GameObject.Find("Academy_Gate_Leaf_L");
            if(!player || !director || !panel || !intro || !leaf || !director.InProgress)
            {
                Record("FAIL: missing arrival or early skip"); Finish(1); yield break;
            }
            var closed=leaf.transform.position;
            var targets=new[]{new Vector3(-1.65f,0,-29.95f),new Vector3(6.24f,0,-29.95f),
                panel.transform.position+Vector3.back*1.30f};
            var input=player.GetComponent<PlayerInteractor>();
            int waypoint=0,cable=0;
            bool requested=false;
            for(int frame=0;frame<12*55;frame++)
            {
                if(frame%12==0)Record($"frame={frame} waypoint={waypoint} cable={cable} at={player.transform.position}");
                if(frame==0 || frame==24 || frame==120)WriteFrame(Path.Combine(output,$"arrival-{frame}.png"));
                if(video)WriteVideoFrame(output,frame);
                if(!director.Connected && (intro.IsIntroFinished || Vector3.Distance(leaf.transform.position,closed)>.001f))
                { Record("FAIL: gate or chapter advanced before three cable contacts");break; }
                if(intro.IsIntroFinished)
                {
                    bool ok=cable==3 && director.Connected && !director.InProgress &&
                        !MetroCheckpoint.PendingAcademyArrival && player.AllowMovement &&
                        player.transform.position.z>-24.68f && Vector3.Distance(leaf.transform.position,closed)>4;
                    WriteFrame(Path.Combine(output,"parked.png"));
                    Record($"Parking verified={ok}");
                    Finish(ok && errors==0 ? 0:1);yield break;
                }
                if(!requested && director.CanUsePanel)
                {
                    if(waypoint<targets.Length)
                    {
                        var delta=Vector3.ProjectOnPlane(targets[waypoint]-player.transform.position,Vector3.up);
                        if(delta.magnitude<.13f)waypoint++;
                        else
                        {
                            player.AllowMovement=false;
                            player.SetInteractionHeading(true,Quaternion.LookRotation(delta).eulerAngles.y);
                            player.MoveForInteraction(Vector3.ClampMagnitude(delta,1.9f*Time.deltaTime),Time.deltaTime);
                        }
                    }
                    else
                    {
                        player.SetInteractionHeading(false);player.AllowMovement=true;
                        requested=true;panel.Interact(input);
                    }
                }
                if(director.ReadyForCable && cable<3)
                {
                    WriteFrame(Path.Combine(output,$"connection-{cable+1}.png"));
                    director.ChooseCable(cable++);
                }
                yield return end;
            }
            Record("FAIL: arrival did not finish");Finish(1);
        }

        private IEnumerator Start()
        {
            output=Environment.GetEnvironmentVariable("TLB_QA_OUTPUT") ?? Path.Combine(Application.persistentDataPath,"VisualQA");
            Directory.CreateDirectory(output);
            video=Environment.GetEnvironmentVariable("TLB_QA_VIDEO")!="false";
            Application.logMessageReceived+=OnLog;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=30;
            Time.captureFramerate=30;
            Screen.SetResolution(1920,1080,false);
            if (SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Record("FAIL: Null graphics device"); Finish(1); yield break;
            }
            Record("Graphics: "+SystemInfo.graphicsDeviceName+"; "+SystemInfo.graphicsDeviceType);
            if(reviewArrival){yield return Arrival();yield break;}
            yield return new WaitForSecondsRealtime(2f);
            // Linux disables the touch root before MobileControlsUI.Start can install
            // the real developer menu. Enable it once after the platform startup pass.
            var controls = FindFirstObjectByType<MobileControlsUI>(FindObjectsInactive.Include);
            var manager = MobileControlManager.Instance;
            Record($"Bootstrap: scene={gameObject.scene.name} mobile={Application.isMobilePlatform} " +
                $"controls={controls} active={controls != null && controls.isActiveAndEnabled} manager={manager}");
            if (!Application.isMobilePlatform && controls != null && !controls.isActiveAndEnabled && manager != null)
            {
                manager.SetMobileUIActive(true);
                yield return null;
            }
            for (int n=0;n<300;n++)
            {
                player=FindFirstObjectByType<FirstPersonController>();
                menu=FindFirstObjectByType<DeveloperCheatMenu>();
                camera=Camera.main;
                if (player!=null && menu!=null && camera!=null) break;
                yield return null;
            }
            if (player==null || menu==null || camera==null)
            {
                Record($"FAIL: player={player} menu={menu} camera={camera} " +
                    $"controlsActive={controls != null && controls.isActiveAndEnabled} menuEnabled={DeveloperTestSession.MenuEnabled}");
                Finish(1);
                yield break;
            }
            Record($"Ready: player={player.name} menu={menu.name} camera={camera.name}");
            manager?.ApplyPlatformControls();
            yield return Screenshot(Path.Combine(output,"spawn.png"));
            string selected = Environment.GetEnvironmentVariable("TLB_QA_STAGE");
            bool isolated = !string.IsNullOrWhiteSpace(selected);
            var anchors = new HashSet<int>();
            if (isolated)
            {
                foreach (string token in selected.Split(','))
                {
                    if (int.TryParse(token,out int stage) && stage >= 0 && stage <= 39 && anchors.Add(stage)) continue;
                    Record("FAIL: expected distinct developer anchors 0..39 separated by commas");
                    Finish(1);
                    yield break;
                }
            }
            var stages=FindObjectsByType<DeveloperDestination>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                .Where(d=>isolated ? anchors.Contains(d.Stage) : d.Stage>=31&&d.Stage<=39).OrderBy(d=>d.Stage).ToArray();
            Record("Isolated developer setup, not a playthrough. Discovered anchors: "+stages.Length);
            if (stages.Length!=(isolated ? anchors.Count : 9) || stages.Select(d=>d.Stage).Distinct().Count()!=stages.Length ||
                stages.Any(d=>d.Sector==null))
            {
                Record("FAIL: missing, unbound or duplicate developer anchors");
                Finish(1);
                yield break;
            }
            foreach(var destination in stages)
            {
                if(!isolated && destination.Stage==39 && !video) continue;
                // The moving train retires station sectors; keep it last.
                if(!isolated && destination.Stage==38 && video) continue;
                bool moved=false;
                yield return Jump(destination,b=>moved=b);
                if(!moved){Finish(1); yield break;}
                string folder=Path.Combine(output,"stage-"+destination.Stage.ToString("00"));
                Directory.CreateDirectory(folder);
                Record("STAGE "+destination.Stage+" "+destination.Label+" player="+player.transform.position);
                Record($"Snapshot {Screen.width}x{Screen.height} frame={Time.frameCount} " +
                    $"allocatedBytes={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} " +
                    $"managedBytes={UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()} " +
                    $"objective={ChapterObjectiveManager.Instance?.VisibleObjective}");
                if (destination.Stage == 22 && video)
                {
                    yield return RecordScanner(folder);
                    continue;
                }
                if (destination.Stage == 25 && video)
                {
                    yield return RecordReceptionOpening(folder);
                    continue;
                }
                if (isolated && video && destination.Stage<31)
                {
                    yield return RecordFrames(folder,15f);
                    continue;
                }
                if(destination.Stage>=38)
                {
                    if(video)
                    {
                        var ride = FindFirstObjectByType<MetroJourney>();
                        var expansion = FindFirstObjectByType<MetroExpansion>();
                        yield return RecordFrames(folder,destination.Stage==38 ? 85f : 52f, expansion);
                        if (ride==null || expansion==null || expansion.Stage!=MetroStage.Complete ||
                            ride.WindowBlows!=MetroJourney.ExpectedBlows || ride.WindowContactFaults!=0)
                        {
                            Record($"FAIL: journey stage={expansion?.Stage} strikes={ride?.WindowBlows} contact faults={ride?.WindowContactFaults}");
                            failure=true;
                        }
                        else Record($"Window: {ride.WindowBlows} strike markers, no digit-plane faults, Complete");
                    }
                    else yield return Screenshot(Path.Combine(folder,"gameplay.png"));
                    continue;
                }
                // Allow the real atmosphere transition to settle before taking
                // comparable baseline frames after an isolated developer jump.
                yield return new WaitForSeconds(.85f);
                yield return Screenshot(Path.Combine(folder,"gameplay.png"));
                // Record the actual room without the portable light at the same
                // camera pose; restore the original switch before any interactions.
                var torch = FindFirstObjectByType<FlashlightController>();
                if (torch != null && torch.isActiveAndEnabled && !torch.IsPhysicsDropped && !torch.HasSequenceAim)
                {
                    bool wasOn = torch.IsOn;
                    if (wasOn) torch.ToggleFlashlight();
                    yield return new WaitForSeconds(.35f);
                    if (!torch.IsOn)
                    {
                        yield return Screenshot(Path.Combine(folder,"room-light-only.png"));
                        Record("Lighting: real flashlight-off frame at stage "+destination.Stage);
                    }
                    else Record("Lighting: flashlight-only comparison unavailable at stage "+destination.Stage);
                    if (torch.IsOn != wasOn) torch.ToggleFlashlight();
                    yield return new WaitForSeconds(.25f);
                }
                // Use the existing studio camera, not an invented replacement scene.
                var studio=gameObject.AddComponent<DeveloperCaptureCamera>();
                if(!studio.Begin(camera,player.transform))
                { Record("FAIL: studio unavailable"); failure=true; Destroy(studio); continue; }
                Vector3 eye=camera.transform.position;
                float yaw=player.transform.eulerAngles.y;
                for(int angle=0;angle<8;angle++)
                {
                    studio.Frame(new DeveloperCaptureCamera.Shot(eye,Quaternion.Euler(0,yaw+45*angle,0),70f));
                    yield return Screenshot(Path.Combine(folder,"view-"+angle.ToString("00")+".png"));
                }
                var names=destination.Stage switch {
                    32=>new[]{"Generator_Power_Lead","Charge_Connection_Box"},
                    35=>new[]{"Service_Threshold_Floor","Service_Observation_Threshold_Roof"},
                    36=>new[]{"Hydraulic_Lock_Handwheel","Rail_Observation_Glass"},
                    _=>new[]{"Metro_HATTES_Screen"}
                };
                foreach(string name in names)
                {
                    var target=destination.Sector.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
                    if(target==null) continue;
                    Vector3 aim=target.position;
                    Vector3 delta=eye-aim;
                    if(delta.sqrMagnitude<.01f) delta=-target.forward;
                    Vector3 pos=aim+delta.normalized*Mathf.Min(delta.magnitude,2.2f);
                    // Do not place a close-up camera through a wall.
                    if(Physics.Linecast(eye,pos,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                        pos=eye;
                    studio.Frame(new DeveloperCaptureCamera.Shot(pos,Quaternion.LookRotation(aim-pos,Vector3.up),62f));
                    yield return Screenshot(Path.Combine(folder,name+".png"));
                }
                studio.End(); Destroy(studio);
                yield return null;
                if(destination.Stage==36 || destination.Stage==32)
                {
                    var wanted=destination.Stage==36?"ReleaseBarrierLock":"PickUpCable";
                    var target=destination.Sector.GetComponentsInChildren<MetroInteraction>(true)
                        .FirstOrDefault(x=>Convert.ToString(typeof(MetroInteraction).GetField("action",Private)?.GetValue(x))==wanted);
                    if(target==null || !target.CanInteract()) {Record("NOT TESTED: "+wanted+" unavailable");failure=true;continue;}
                    // Invoke normal interaction entry point (not a stage-advance shortcut).
                    var interactor=player.GetComponent<PlayerInteractor>();
                    if(interactor==null) { failure=true; continue; }
                    var inventory = player.GetComponent<PlayerInventory>();
                    var animation = player.GetComponentInChildren<ProtagonistAnimationController>();
                    Record($"ACTION {wanted} equipment={inventory?.EquippedItem?.Definition?.DisplayName ?? "stored"}, " +
                        $"handHoldingFestek={animation?.IsHoldingFestek}, distance={Vector3.Distance(player.transform.position,target.transform.position):F2}m");
                    if (animation != null && animation.IsHoldingFestek)
                    {
                        Record("FAIL: developer destination left Feştek in hand for a manual interaction");
                        failure = true;
                        continue;
                    }
                    target.Interact(interactor);
                    if(video) yield return RecordFrames(Path.Combine(folder,wanted),8f);
                    else yield return new WaitForSeconds(8f);
                    var metro=FindFirstObjectByType<MetroExpansion>();
                    Record("ACTION "+wanted+" post-stage="+(metro!=null?metro.Stage.ToString():"missing"));
                    if (wanted=="PickUpCable" && (metro==null || !metro.Available(MetroAction.ConnectCable)))
                    {
                        Record("FAIL: cable pickup did not enable connection");
                        failure=true;
                    }
                    if (wanted == "PickUpCable" && metro != null && metro.Available(MetroAction.ConnectCable))
                        yield return TestCableConnection(destination, metro, interactor, folder);
                    if(wanted=="ReleaseBarrierLock" && (metro==null||metro.Stage!=MetroStage.BarrierUnlocked)) failure=true;
                    yield return Screenshot(Path.Combine(folder,"after-"+wanted+".png"));
                }
            }
            Finish(failure||errors>0?1:0);
        }
        private IEnumerator Jump(DeveloperDestination d,Action<bool> done)
        {
            var open=typeof(DeveloperCheatMenu).GetMethod("Open",Private);
            var teleport=typeof(DeveloperCheatMenu).GetMethod("Teleport",Private);
            if(open==null||teleport==null){Record("FAIL: developer menu API changed");done(false);yield break;}
            try {open.Invoke(menu,null);}
            catch(Exception ex){Record("FAIL: menu "+ex);done(false);yield break;}
            if(!DeveloperCheatMenu.IsOpen){Record("FAIL: menu refused stage "+d.Stage);done(false);yield break;}
            try {teleport.Invoke(menu,new object[]{d,true,false,false});}
            catch(Exception ex){Record("FAIL: teleport "+ex);done(false);yield break;}
            var loading=typeof(DeveloperCheatMenu).GetField("teleporting",Private);
            for(int n=0;n<300 && DeveloperCheatMenu.IsOpen;n++)
            {
                if (loading?.GetValue(menu) is false) break;
                yield return null;
            }
            bool ok=!DeveloperCheatMenu.IsOpen && Vector3.Distance(player.transform.position,d.transform.position)<2f;
            if (!ok)
            {
                var message=typeof(DeveloperCheatMenu).GetField("status",Private)?.GetValue(menu) as UnityEngine.UI.Text;
                Record($"FAIL: safe teleport {d.Stage} menu={DeveloperCheatMenu.IsOpen} sector={d.Sector.name} " +
                    $"active={d.Sector.activeInHierarchy} player={player.transform.position} target={d.transform.position} " +
                    $"movement={player.AllowMovement} reason={message?.text}");
            }
            done(ok);
            if (ok) yield return new WaitForSeconds(.5f);
        }
        private IEnumerator Screenshot(string path)
        {
            yield return new WaitForEndOfFrame();
            WriteFrame(path);
        }
        private static void WriteFrame(string path)
        {
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            try {File.WriteAllBytes(path,tex.EncodeToPNG());}
            finally {Destroy(tex);}
        }

        private static void WriteVideoFrame(string folder, int frame)
        {
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (frame == 0) File.WriteAllBytes(Path.Combine(folder, "frame-00000.png"), texture.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(folder, $"frame-{frame:00000}.jpg"), texture.EncodeToJPG(96));
            }
            finally { Destroy(texture); }
        }
        private IEnumerator TestCableConnection(DeveloperDestination destination, MetroExpansion metro,
            PlayerInteractor interactor, string folder)
        {
            var target = destination.Sector.GetComponentsInChildren<MetroInteraction>(true)
                .FirstOrDefault(item => Equals(typeof(MetroInteraction).GetField("action", Private)?.GetValue(item),
                    MetroAction.ConnectCable));
            var profile = target != null ? target.GetComponent<InteractionTarget>() : null;
            var stand = profile != null ? profile.StandAnchor : null;
            if (stand == null)
            {
                Record("FAIL: no authored cable socket or stance");
                failure = true;
                yield break;
            }

            target.Interact(interactor);
            if (metro.Busy || metro.Stage != MetroStage.EnergyRoom)
            {
                Record("FAIL: cable connection accepted from pickup distance");
                failure = true;
                yield break;
            }

            var marker = new GameObject("Visual QA cable stance");
            var anchor = marker.AddComponent<DeveloperDestination>();
            marker.transform.position = stand.position + destination.Sector.transform.right * .28f;
            anchor.Configure(32, destination.Label, destination.Sector);
            bool safe = anchor.TryGetSafePosition(player.GetComponent<CharacterController>(), out Vector3 floor);
            Destroy(marker);
            if (!safe)
            {
                Record("FAIL: cable approach has no safe floor");
                failure = true;
                yield break;
            }
            Vector3 heading = Vector3.ProjectOnPlane(profile.HandTarget.position - floor, Vector3.up);
            player.RelocateForDeveloper(floor, Quaternion.LookRotation(heading));
            Physics.SyncTransforms();
            yield return null;
            target.Interact(interactor);
            if (video) yield return RecordFrames(Path.Combine(folder, "ConnectCable"), 2f);
            else yield return new WaitForSeconds(2f);

            var socket = typeof(MetroExpansion).GetField("cableSocket", Private)?.GetValue(metro) as Transform;
            var plug = typeof(MetroExpansion).GetField("cableConnector", Private)?.GetValue(metro) as Transform;
            bool seated = IsSeated();
            metro.Restore();
            bool restored = IsSeated();
            Record($"Cable interaction from offset stance: seated={seated} restored={restored}");
            if (!seated || !restored) failure = true;
            else
            {
                // Continue through the real inventory, socket and rotation entry points.
                // A seated cable by itself is not an accepted charging-room test.
                var charge = StartCoroutine(DriveCharge(destination, metro, interactor));
                if (video) yield return RecordFrames(Path.Combine(folder, "ChargeAndRetrieve"), 26f);
                yield return charge;
                bool completed = metro.Stage == MetroStage.DistributionRoom;
                Record($"Cable-to-charge-and-retrieve: stage={metro.Stage}, completed={completed}");
                if (!completed) failure = true;
                yield return Screenshot(Path.Combine(folder, "after-charge.png"));
            }

            bool IsSeated() => metro.Stage == MetroStage.CableConnected && socket != null && plug != null &&
                (socket.position - plug.position).sqrMagnitude < .000001f && Quaternion.Angle(plug.rotation, socket.rotation) < .2f;
        }

        private IEnumerator DriveCharge(DeveloperDestination destination, MetroExpansion metro, PlayerInteractor interactor)
        {
            var dock = typeof(MetroExpansion).GetField("chargingDock", Private)?.GetValue(metro) as FestekDockEndpoint;
            var socket = dock != null ? dock.Socket : null;
            var profile = socket != null ? socket.GetComponent<InteractionTarget>() : null;
            var stand = profile != null ? profile.StandAnchor : null;
            var inventory = player.GetComponent<PlayerInventory>();
            var device = FindFirstObjectByType<FestekItem>(FindObjectsInactive.Include);
            var item = device != null && inventory != null ?
                inventory.PhysicalItems.FirstOrDefault(entry => entry.Definition == device.Definition) : null;
            if (stand == null || item == null || !socket.CanInteract())
            {
                Record("FAIL: charging socket, stance or inventory Feştek missing");
                failure = true;
                yield break;
            }

            // Isolated developer stance only; do not write any progress flag.
            var marker = new GameObject("Visual QA charging stance");
            var anchor = marker.AddComponent<DeveloperDestination>();
            marker.transform.position = stand.position;
            anchor.Configure(32, destination.Label, destination.Sector);
            bool safe = anchor.TryGetSafePosition(player.GetComponent<CharacterController>(), out Vector3 floor);
            Destroy(marker);
            if (!safe) { Record("FAIL: charger approach has no safe floor"); failure = true; yield break; }
            Vector3 heading = Vector3.ProjectOnPlane(socket.InsertionAnchor.position - floor, Vector3.up);
            if (heading.sqrMagnitude < .001f) { Record("FAIL: charger facing invalid"); failure = true; yield break; }
            player.RelocateForDeveloper(floor, Quaternion.LookRotation(heading));
            Physics.SyncTransforms();
            yield return null;
            if (!inventory.IsEquipped(device)) inventory.ToggleEquipment(item);
            for (float t = 0; t < 4f && (!inventory.IsEquipped(device) || inventory.IsTransferring); t += Time.deltaTime)
                yield return null;
            if (!inventory.IsEquipped(device) || inventory.IsTransferring)
            { Record("FAIL: ordinary inventory equip did not complete"); failure = true; yield break; }
            socket.Interact(interactor);
            for (float t = 0; t < 5f && socket.SocketState != FestekSocketState.Activating; t += Time.deltaTime)
                yield return null;
            if (socket.SocketState != FestekSocketState.Activating)
            { Record("FAIL: charger insertion did not reach rotation"); failure = true; yield break; }

            // Send the same delta input consumed by the normal rotation control.
            // The production regrasp, acceptance and charge sequence must run.
            for (float t = 0; t < 3f && !socket.IsActivated; t += .10f)
            {
                socket.ApplyRotationDelta(10f);
                yield return new WaitForSeconds(.10f);
            }
            if (!socket.IsActivated || dock.Item != device)
            { Record("FAIL: charger rotation did not authorize the real device"); failure = true; yield break; }
            for (float t = 0; t < 9f && metro.Stage == MetroStage.CableConnected; t += Time.deltaTime)
                yield return null;
            if (metro.Stage != MetroStage.Charged || dock.Item != device)
            { Record($"FAIL: charging did not reach Charged ({metro.Stage})"); failure = true; yield break; }
            if (!socket.CanInteract())
            { Record("FAIL: charged Feştek cannot be retrieved"); failure = true; yield break; }
            socket.Interact(interactor);
            for (float t = 0; t < 5f && metro.Stage == MetroStage.Charged; t += Time.deltaTime)
                yield return null;
            if (metro.Stage != MetroStage.DistributionRoom || dock.Item != null)
            { Record("FAIL: Feştek retrieval did not advance distribution"); failure = true; }
        }

        private IEnumerator RecordScanner(string folder)
        {
            var scanner = FindFirstObjectByType<Cinematics.MatenFirstContact>();
            if (scanner == null)
            {
                Record("FAIL: scanner missing");
                failure = true;
                yield break;
            }
            var hatch = typeof(Cinematics.MatenFirstContact).GetField("hatchLeft", Private)?.GetValue(scanner) as Transform;
            var second = typeof(Cinematics.MatenFirstContact).GetField("hatchRight", Private)?.GetValue(scanner) as Transform;
            var beam = typeof(Cinematics.MatenFirstContact).GetField("greenLight", Private)?.GetValue(scanner) as Light;
            if (hatch == null || second == null || beam == null)
            {
                Record("FAIL: scanner missing");
                failure = true;
                yield break;
            }
            bool opened = false;
            yield return RecordFrames(folder, 16f, inspect: () =>
            {
                opened |= beam.enabled && Quaternion.Angle(hatch.localRotation, Quaternion.identity) > 75f &&
                    Quaternion.Angle(second.localRotation, Quaternion.identity) > 75f;
            });
            bool closed = Closed();
            bool scanned = HattesProgress.Has("MatenFirstScan");
            scanner.ResetForDeveloper();
            bool restored = Closed();
            Record($"Scanner: opened={opened} scanned={scanned} closed={closed} restored={restored}");
            if (!opened || !scanned || !closed || !restored) failure = true;

            bool Closed() => !beam.enabled && Quaternion.Angle(hatch.localRotation, Quaternion.identity) < 1f &&
                Quaternion.Angle(second.localRotation, Quaternion.identity) < 1f;
        }

        private IEnumerator RecordReceptionOpening(string folder)
        {
            var entry = GameObject.Find("North_Future_Clearance")?.GetComponent<SecurityAccessDoor>();
            var vestibule = entry != null ? entry.transform.Find("Transit_Fixed_Entrance_Vestibule") : null;
            var leaf = entry != null ? entry.transform.Find("Sealed_Tracked_Leaf") : null;
            if (vestibule == null || leaf == null || entry.IsOpen)
            {
                Record("FAIL: reception opening must start with a closed leaf and an existing vestibule");
                failure = true;
                yield break;
            }
            var fixedMeshes = vestibule.GetComponentsInChildren<Renderer>()
                .Concat(entry.transform.parent.GetComponentsInChildren<Renderer>().Where(r =>
                    r.name.StartsWith("Reception_Far_Wall_", StringComparison.Ordinal)))
                .Concat(entry.transform.Cast<Transform>().Where(t =>
                    t.name == "Reinforced_Jamb" || t.name == "Sealed_Headframe")
                    .SelectMany(t => t.GetComponentsInChildren<Renderer>())).ToArray();
            var matrices = fixedMeshes.Select(renderer => renderer.localToWorldMatrix).ToArray();
            var centers = fixedMeshes.Select(renderer => renderer.bounds.center).ToArray();
            var leafStart = leaf.position;
            bool stable = fixedMeshes.Length >= 13;
            bool before = false, during = false, after = false;
            // Use the player camera at the frontal approach shown in the owner report.
            // This is a QA-only anchor, not a camera turn or move in the game sequence.
            var marker = new GameObject("Visual QA frontal reception stance");
            marker.transform.position = entry.transform.TransformPoint(new Vector3(0f,.025f,-7.55f));
            var anchor = marker.AddComponent<DeveloperDestination>();
            anchor.Configure(25, "Resepsiyon", entry.transform.parent.gameObject);
            bool safe = anchor.TryGetSafePosition(player.GetComponent<CharacterController>(), out Vector3 floor);
            Destroy(marker);
            if (!safe)
            {
                Record("FAIL: the frontal reception approach is obstructed");
                failure = true;
                yield break;
            }
            player.RelocateForDeveloper(floor, entry.transform.rotation);
            Vector3 direction = entry.transform.position - player.transform.position;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            player.SetScriptedGazeOverride(true, yaw, 0f);
            try
            {
                yield return RecordFrames(folder, 6f, inspect: () =>
                {
                    float travel = Vector3.Distance(leaf.position, leafStart);
                    if (!before && travel < .001f)
                    {
                        WriteFrame(Path.Combine(folder, "door-closed.png"));
                        before = true;
                    }
                    if (!during && travel > 1.12f && travel < 1.98f)
                    {
                        WriteFrame(Path.Combine(folder, "door-mid-travel.png"));
                        during = true;
                    }
                    if (!after && entry.IsOpen)
                    {
                        WriteFrame(Path.Combine(folder, "door-open.png"));
                        after = true;
                    }
                    for (int i = 0; i < fixedMeshes.Length; i++)
                    {
                        var renderer = fixedMeshes[i];
                        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                            renderer.localToWorldMatrix != matrices[i] ||
                            (renderer.bounds.center - centers[i]).sqrMagnitude > .000001f)
                            stable = false;
                    }
                });
            }
            finally { player.SetScriptedGazeOverride(false, 0f, 0f); }
            if (!stable || !before || !during || !after || (leaf.position - leafStart).sqrMagnitude < 1f)
            {
                Record($"FAIL: reception opening stable={stable} before={before} during={during} after={after} leaf travel={Vector3.Distance(leaf.position, leafStart):F2}");
                failure = true;
            }
            else Record("Reception opening: fixed doorway stayed active and unchanged on every captured frame");
        }

        private IEnumerator RecordFrames(string folder,float seconds,MetroExpansion journey=null, Action inspect=null)
        {
            Directory.CreateDirectory(folder);
            int frames = Mathf.RoundToInt(seconds*30);
            var config = AudioSettings.GetConfiguration();
            int channels = config.speakerMode switch {
                AudioSpeakerMode.Mono => 1, AudioSpeakerMode.Quad => 4,
                AudioSpeakerMode.Surround => 5, AudioSpeakerMode.Mode5point1 => 6,
                AudioSpeakerMode.Mode7point1 => 8, _ => 2
            };
            // Offline mixer, one block per captured frame, even on a headless audio host.
            // Do not record wall-clock output while software GL is slower than real time.
            bool mixing = AudioRenderer.Start();
            if (!mixing) { Record("FAIL: offline audio unavailable"); failure=true; }
            long samples = 0;
            float peak = 0;
            bool renderError = false;
            try
            {
                using var audio = new BinaryWriter(File.Create(Path.Combine(folder,"mix.f32")));
                File.WriteAllText(Path.Combine(folder,"mix.txt"),$"{config.sampleRate} {channels}\n");
                var end = new WaitForEndOfFrame();
                for (int frame=0;frame<frames;frame++)
                {
                    yield return end;
                    if (mixing)
                    {
                        int count = AudioRenderer.GetSampleCountForCaptureFrame();
                        using var block = new Unity.Collections.NativeArray<float>(channels*count,Unity.Collections.Allocator.Temp);
                        if (!AudioRenderer.Render(block)) renderError=true;
                        for (int i=0;i<block.Length;i++)
                        {
                            float sample = block[i];
                            audio.Write(sample);
                            peak = Mathf.Max(peak,Mathf.Abs(sample));
                        }
                        samples += count;
                    }
                    inspect?.Invoke();
                    WriteVideoFrame(folder, frame);
                    if (journey!=null && journey.Stage==MetroStage.Complete)
                    {
                        frames=frame+1;
                        seconds=frames/30f;
                        break;
                    }
                }
            }
            finally { if (mixing) AudioRenderer.Stop(); }
            File.WriteAllText(Path.Combine(folder,"frames.txt"),frames.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Record($"Mix: {folder} frames={frames} samples/channel={samples} rate={config.sampleRate} channels={channels} peak={peak}");
            if (renderError || !(peak>0) || Math.Abs(samples - seconds*config.sampleRate) > config.sampleRate*.08f)
            {
                Record("FAIL: silent, failed or drifting capture mix");
                failure=true;
            }
        }
        private void OnLog(string message,string stack,LogType type)
        {
            if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert)
            {errors++; Record(type+": "+message+" "+stack);}
        }
        private void Record(string s)
        {
            report.Add(s);
            Debug.Log("VisualQA: "+s);
            File.AppendAllText(Path.Combine(output,"progress.txt"),s+Environment.NewLine);
        }
        private void Finish(int code)
        {
            Application.logMessageReceived-=OnLog;
            report.Add("Runtime errors: "+errors);
            report.Add("Result: "+code+" (desktop software-rendered preview, not Android acceptance)");
            File.WriteAllLines(Path.Combine(output,"report.txt"),report);
            Application.Quit(code);
        }
    }
}
