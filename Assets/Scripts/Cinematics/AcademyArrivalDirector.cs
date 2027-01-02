using System.Collections;
using TheLastBell.Gameplay;
using TheLastBell.Interaction;
using TheLastBell.Player;
using TheLastBell.UI;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBell.Cinematics
{
    // The arrival remains in AbandonedSchool: actual actor, original car, physical gate and colliding floor.
    public sealed class AcademyArrivalDirector : MonoBehaviour
    {
        public const string CompletedFlag = "AcademyArrivalV1";
        [SerializeField] private Transform sedan, panel;
        [SerializeField] private Transform[] leaves, plugs, sockets, wireAnchors;
        [SerializeField] private LineRenderer[] wires;
        private Vector3[] closed;
        private readonly bool[] joined = new bool[3];
        private FirstPersonController player;
        private PlayerInteractor interactor;
        private ProtagonistAnimationController rig;
        private CameraModeController view;
        private BoxCollider carCollider;
        private Transform driverDoor;
        private FlashlightController arrivalFlashlight;
        private float boundaryCooldown;
        private static readonly int[] CableOrder = { 1, 2, 0 };
        private ChapterObjectiveManager objectives;
        private Canvas cableCanvas;
        private Text status;
        private Button[] buttons;
        private bool active, waiting, focused, busy, pointerOwned, actorLocked;
        private Vector3 parkedPosition;
        private Quaternion parkedRotation;
        private static readonly Vector3 StopPosition = new Vector3(0,.01f,-33.8f);
        internal static readonly Vector3 StopEye = StopPosition + new Vector3(-.38f,1.19f,-.035f);
        private static readonly string[] CableNames = {"KIRMIZI", "SARI", "MAVİ"};
        public bool InProgress => active;
        public bool ReadyForCable => focused && !busy;
        public bool Connected => joined[0] && joined[1] && joined[2];
        public static bool CanBind(FirstPersonController actor) =>
            actor && actor.GetComponent<PlayerInteractor>() && actor.GetComponent<CameraModeController>()
            && actor.GetComponentInChildren<ProtagonistAnimationController>(true);
        public bool CanUsePanel => active && waiting && !focused && !busy;
        public bool IsConfigured => sedan != null && panel != null && Valid(leaves,2) &&
            Valid(plugs,3) && Valid(sockets,3) && Valid(wires,3) && Valid(wireAnchors,3);
        private static bool Valid<T>(T[] items,int count) where T:UnityEngine.Object
        {
            if(items==null || items.Length!=count) return false;
            foreach(var item in items) if(item==null) return false;
            return true;
        }

        public void Configure(Transform car,Transform[] gates,Transform board,Transform[] connectors,
            Transform[] terminals,Transform[] anchors,LineRenderer[] cables)
        {
            sedan=car; leaves=gates; panel=board; plugs=connectors; sockets=terminals; wireAnchors=anchors; wires=cables;
            if (closed == null && Valid(leaves,2)) closed=new[]{leaves[0].localPosition,leaves[1].localPosition};
            if (wires != null) for (int i=0;i<wires.Length;i++) if (wires[i] != null) UpdateWire(i);
        }

        private void Awake() => InitializeBindings();

        private void InitializeBindings()
        {
            if(!IsConfigured) return;
            parkedPosition=sedan.position; parkedRotation=sedan.rotation;
            closed=new[]{leaves[0].localPosition,leaves[1].localPosition};
            carCollider=sedan.GetComponent<BoxCollider>();
            driverDoor=sedan.Find("Driver_Door_Hinge");
            for(int i=0;i<3;i++) UpdateWire(i);
        }

        public bool Begin(FirstPersonController actor)
        {
            if(!IsConfigured || actor==null) return false;
            bool forcedNewGame = MetroCheckpoint.PendingAcademyArrival;
            if(DeveloperTestSession.LabMode || (!forcedNewGame && (HattesProgress.Has(CompletedFlag) ||
                HattesProgress.Has(HattesProgress.Tutorial) ||
                HattesProgress.Has(HattesProgress.Started) || HattesProgress.Has(ClassroomRoute.Revealed))))
            {
                RestoreCompletedGate();
                return false;
            }
            if(active) return true;
            if(!CanBind(actor)) return false;
            if(closed==null || carCollider==null) InitializeBindings();
            SetGate(0f);
            player=actor; interactor=actor.GetComponent<PlayerInteractor>(); rig=actor.GetComponentInChildren<ProtagonistAnimationController>(true);
            view=actor.GetComponent<CameraModeController>(); objectives=ChapterObjectiveManager.Instance;
            if(view==null || rig==null || interactor==null) return false;
            view.SetCameraMode(CameraViewMode.FirstPerson);
            arrivalFlashlight=actor.GetComponentInChildren<FlashlightController>(true);
            if(arrivalFlashlight) arrivalFlashlight.SetArrivalStowed(true,true);
            active=true; StartCoroutine(OpeningExit()); return true;
        }

        public void RestoreCompletedGate()
        {
            if(active || !IsConfigured || closed==null) return;
            SetGate(1f);
            for(int i=0;i<3;i++) { joined[i]=true; plugs[i].position=sockets[i].position; UpdateWire(i); }
        }

        private void SetGate(float amount)
        {
            for(int i=0;i<2;i++) leaves[i].localPosition=closed[i]+Vector3.right*((i==0?-1:1)*4.4f*amount);
        }

        private void LockActor()
        {
            actorLocked=true; player.ResetDesktopInputs(); player.AllowMovement=false; interactor.enabled=false;
            player.SetInteractionHeading(true,player.transform.eulerAngles.y);
            MobileControlManager.Instance?.SetIntroActive(true);
        }

        private void UnlockActor()
        {
            actorLocked=false; player.SetInteractionHeading(false); player.SetScriptedGazeOverride(false,0,0);
            player.ResetDesktopInputs(); player.AllowMovement=true; interactor.enabled=true;
            MobileControlManager.Instance?.SetIntroActive(false);
        }

        private void SetObjective(string message)
        {
            if(objectives==null) objectives=ChapterObjectiveManager.Instance;
            objectives?.SetFinaleObjective(message);
        }

        private IEnumerator OpeningExit()
        {
            LockActor(); SetObjective("Giriş kapısı kapalı. Araçtan in.");
            sedan.SetPositionAndRotation(StopPosition,Quaternion.identity);
            Physics.SyncTransforms();
            yield return ExitCar(false);
            waiting=true; UnlockActor();
            SetObjective("Kapının sağındaki elektrik panosuna git ve kabloları bağla.");
        }

        private Vector3 SidePoint(float distance) => sedan.position-sedan.right*distance+sedan.forward*.35f;
        private Vector3 DriverEye => sedan.position+sedan.rotation*(StopEye-StopPosition);

        private IEnumerator ExitCar(bool final)
        {
            // Open the actual hinged mesh first, then move the eye out at seated height before standing.
            view.SetCameraMode(CameraViewMode.FirstPerson);
            view.SetActorHiddenDuringShot(true);
            view.SetFinaleEyePose(DriverEye,sedan.rotation);
            yield return AnimateDoor(0f,64f,.48f);
            if(carCollider!=null) carCollider.enabled=false;
            player.SetStoryPosition(SidePoint(.83f)+Vector3.up*.035f,Quaternion.LookRotation(-sedan.right));
            player.SetCrouch(true); player.SetInteractionHeading(true,player.transform.eulerAngles.y);
            view.SetActorHiddenDuringShot(true);
            Vector3 from=DriverEye;
            Quaternion fromRot=sedan.rotation;
            view.SetFinaleEyePose(from,fromRot);
            float elapsed=0f;
            while(elapsed<1.65f)
            {
                elapsed+=Time.deltaTime;
                float t=Mathf.Clamp01(elapsed/1.65f);
                float fraction=Mathf.SmoothStep(0f,1f,t);
                if(t>.65f) view.SetActorHiddenDuringShot(false);
                Vector3 goal=SidePoint(1.65f);
                Vector3 delta=Vector3.ProjectOnPlane(goal-player.transform.position,Vector3.up);
                if(t>.22f && delta.magnitude>.025f) player.MoveForInteraction(Vector3.ClampMagnitude(delta,Time.deltaTime*1.15f),Time.deltaTime);
                if(t>.72f) player.SetCrouch(false);
                Vector3 outside=SidePoint(1.55f)+Vector3.up*1.18f;
                Vector3 eye=t<.72f ? Vector3.Lerp(from,outside,Mathf.SmoothStep(0f,1f,t/.72f)) :
                    Vector3.Lerp(outside,player.transform.position+Vector3.up*1.61f,Mathf.SmoothStep(0f,1f,(t-.72f)/.28f));
                Quaternion rot=Quaternion.Slerp(fromRot,Quaternion.LookRotation(-sedan.right),fraction);
                view.SetFinaleEyePose(eye,rot);
                yield return null;
            }
            yield return AnimateDoor(64f,0f,.43f);
            if(carCollider!=null) carCollider.enabled=true;
            player.SetCrouch(false);
            view.SetActorHiddenDuringShot(false); view.ClearFinaleEyePose(true);
            if(final)
            {
                player.SetInteractionHeading(true,0f); yield return new WaitForSeconds(.55f);
            }
        }

        private IEnumerator AnimateDoor(float from,float to,float duration)
        {
            if(!driverDoor) yield break;
            for(float t=0;t<1f;t+=Time.deltaTime/duration)
            {
                driverDoor.localRotation=Quaternion.Euler(0,Mathf.SmoothStep(from,to,t),0);
                yield return null;
            }
            driverDoor.localRotation=Quaternion.Euler(0,to,0);
        }

        private IEnumerator ReturnToApproach()
        {
            waiting=false; busy=true; LockActor();
            var hud=Object.FindAnyObjectByType<PlayerHUD>();
            hud?.ShowStatusMessage("Önce buradaki işimi halletmeliyim.");
            var p=player.transform.position;
            Vector3 safe=new Vector3(Mathf.Clamp(p.x,-10f,10f),p.y,Mathf.Clamp(p.z,-40.5f,-27f));
            yield return WalkTo(safe,1.65f,5f);
            busy=false; waiting=true; boundaryCooldown=Time.time+2f; UnlockActor();
            SetObjective("Kapının sağındaki elektrik panosuna git ve kabloları bağla.");
        }

        public void FocusPanel(PlayerInteractor source)
        {
            if(!CanUsePanel || source!=interactor) return;
            waiting=false; busy=true;
            if(Connected) StartCoroutine(ReturnAndPark());
            else StartCoroutine(Focus());
        }

        private IEnumerator Focus()
        {
            LockActor();
            // Align through ordinary character-controller locomotion, never jump into the wall.
            Vector3 target=panel.position+Vector3.back*.78f;
            target.y=player.transform.position.y;
            bool reached=false;
            yield return WalkTo(target,1.35f,3.5f,ok=>reached=ok);
            if(!reached)
            {
                busy=false; waiting=true; UnlockActor();
                SetObjective("Panoya biraz daha yaklaş ve yeniden etkileşime gir.");
                yield break;
            }
            player.SetInteractionHeading(true,0f);
            yield return new WaitForSeconds(.3f);
            Vector3 eye=panel.position+new Vector3(0,.22f,-.75f);
            Quaternion look=Quaternion.LookRotation(panel.position-eye,Vector3.up);
            if(!view.TryGetFirstPersonPose(out Vector3 initialEye,out Quaternion initialRotation))
            { initialEye=Camera.main.transform.position; initialRotation=Camera.main.transform.rotation; }
            view.SetCloseContactCamera(true);
            for(float t=0;t<1f;t+=Time.deltaTime/.45f)
            {
                float f=Mathf.SmoothStep(0,1,t);
                view.SetFinaleEyePose(Vector3.Lerp(initialEye,eye,f),Quaternion.Slerp(initialRotation,look,f));
                yield return null;
            }
            view.SetFinaleEyePose(eye,look);
            focused=true; busy=false;
            PointerUiSession.Begin(); pointerOwned=true;
            MobileControlManager.Instance?.SetInteractionFocus(true);
            ShowCableUi();
        }

        private IEnumerator WalkTo(Vector3 target,float speed,float timeout,System.Action<bool> completed=null)
        {
            float elapsed=0;
            while(elapsed<timeout)
            {
                Vector3 offset=Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up);
                if(offset.magnitude<.12f) { completed?.Invoke(true); yield break; }
                float step=Time.deltaTime;
                if(step>0)
                {
                    player.SetInteractionHeading(true,Quaternion.LookRotation(offset).eulerAngles.y);
                    player.MoveForInteraction(Vector3.ClampMagnitude(offset,speed*step),step);
                    elapsed+=step;
                }
                yield return null;
            }
            completed?.Invoke(Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up).magnitude<.23f);
        }

        private void Update()
        {
            if(actorLocked && player!=null && Time.timeScale>0)
            {
                player.AllowMovement=false;
                if(interactor.enabled) interactor.enabled=false;
            }
            if(active && waiting && !busy && player && Time.timeScale>0 && Time.time>=boundaryCooldown)
            {
                Vector3 p=player.transform.position;
                if(Mathf.Abs(p.x)>12f || p.z < -43f)
                { StartCoroutine(ReturnToApproach()); return; }
            }
            if(!focused || busy || Time.timeScale<=0) return;
            if(Input.GetKeyDown(KeyCode.Escape)) { StartCoroutine(ClosePanel(false)); return; }
            if(Input.GetKeyDown(KeyCode.Alpha1)) ChooseCable(0);
            else if(Input.GetKeyDown(KeyCode.Alpha2)) ChooseCable(1);
            else if(Input.GetKeyDown(KeyCode.Alpha3)) ChooseCable(2);
            else if(Input.GetKeyDown(KeyCode.E))
                for(int i=0;i<3;i++) if(!joined[CableOrder[i]]) { ChooseCable(CableOrder[i]); break; }
        }

        public void ChooseCable(int index)
        {
            if(!focused || busy || index<0 || index>=3 || joined[index]) return;
            int next=0; while(next<3 && joined[CableOrder[next]]) next++;
            if(next>=3) return;
            if(CableOrder[next]!=index)
            { status.text="Yanlış sıra. Soketlerin yanındaki çentikleri say."; return; }
            busy=true; StartCoroutine(Connect(index));
        }

        private IEnumerator Connect(int index)
        {
            RefreshCableUi();
            var grip=HandGripProfile.Handle;
            Vector3 start=plugs[index].position, end=sockets[index].position;
            Quaternion rotation=Quaternion.Euler(0,0,-90);
            // Individual hand contact: reach, physically carry plug along an arch, seat, release.
            for(float t=0;t<1f;t+=Time.deltaTime/.48f)
            {
                rig.PoseCalibratedGrip(PreferredInteractionHand.Right,start,rotation,grip.Close(Mathf.SmoothStep(.2f,1f,t)),Mathf.SmoothStep(0,1,t));
                yield return null;
            }
            for(float t=0;t<1f;t+=Time.deltaTime/.80f)
            {
                float f=Mathf.SmoothStep(0,1,t);
                Vector3 p=Vector3.Lerp(start,end,f)+Vector3.back*(Mathf.Sin(f*Mathf.PI)*.12f);
                plugs[index].position=p; UpdateWire(index);
                rig.PoseCalibratedGrip(PreferredInteractionHand.Right,p,rotation,grip,1f);
                yield return null;
            }
            plugs[index].position=end; UpdateWire(index); joined[index]=true;
            for(float t=0;t<1f;t+=Time.deltaTime/.30f)
            {
                rig.PoseCalibratedGrip(PreferredInteractionHand.Right,end,rotation,grip.Close(1-t),1-t);
                yield return null;
            }
            rig.ClearPhysicalContact(PreferredInteractionHand.Right);
            busy=false; RefreshCableUi();
            if(Connected) yield return ClosePanel(true);
        }

        private void UpdateWire(int i)
        {
            Vector3 from=wireAnchors[i].position,to=plugs[i].position;
            for(int j=0;j<wires[i].positionCount;j++)
            {
                float t=j/(float)(wires[i].positionCount-1);
                wires[i].SetPosition(j,Vector3.Lerp(from,to,t)+Vector3.back*(Mathf.Sin(t*Mathf.PI)*.13f)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*.035f));
            }
        }

        private IEnumerator ClosePanel(bool solved)
        {
            busy=true; focused=false;
            if(cableCanvas!=null) cableCanvas.gameObject.SetActive(false);
            ReleasePointer();
            rig.ClearPhysicalContact(PreferredInteractionHand.Right);
            // Physically withdraw to the actor eye rather than cutting the camera.
            if(view.TryGetFirstPersonPose(out Vector3 backEye,out Quaternion backRot))
            {
                Vector3 closeEye=panel.position+new Vector3(0,.22f,-.75f);
                Quaternion closeRot=Quaternion.LookRotation(panel.position-closeEye,Vector3.up);
                for(float t=0;t<1f;t+=Time.deltaTime/.55f)
                {
                    float f=Mathf.SmoothStep(0,1,t);
                    view.SetFinaleEyePose(Vector3.Lerp(closeEye,backEye,f),Quaternion.Slerp(closeRot,backRot,f));
                    yield return null;
                }
            }
            view.SetCloseContactCamera(false); view.ClearFinaleEyePose(true);
            if(!solved || !Connected) { waiting=true; busy=false; UnlockActor(); yield break; }
            SetObjective("Bağlantı tamamlandı. Kapı açılıyor.");
            for(float t=0;t<1f;t+=Time.deltaTime/2.35f)
            {
                SetGate(Mathf.SmoothStep(0,1,t)); yield return null;
            }
            SetGate(1); Physics.SyncTransforms();
            yield return new WaitForSeconds(.5f);
            yield return ReturnAndPark();
        }

        private IEnumerator ReturnAndPark()
        {
            if(!Connected) { busy=false; waiting=true; UnlockActor(); yield break; }
            SetObjective("Araca dön ve avluya gir.");
            LockActor();
            // Walk clear of the masonry / front of the stationary car before approaching driver's side.
            bool reached=false;
            yield return WalkTo(new Vector3(0,0,-29.9f),1.8f,8f,ok=>reached=ok);
            if(reached) yield return WalkTo(new Vector3(-2.05f,0,-30.25f),1.8f,5f,ok=>reached=ok);
            if(reached) yield return WalkTo(SidePoint(1.65f),1.8f,6f,ok=>reached=ok);
            if(!reached)
            {
                // If the player obstructs the authored walking route, give control back and allow retry at panel.
                waiting=true; busy=false; UnlockActor(); SetObjective("Yol açık. Panoya dönerek araç sekansını tekrar başlat.");
                yield break;
            }
            yield return AnimateDoor(0f,64f,.48f);
            if(carCollider!=null) carCollider.enabled=false;
            player.SetInteractionHeading(true,90f); player.SetCrouch(true);
            Vector3 from=player.transform.position+Vector3.up*1.58f;
            Quaternion fromRot=Quaternion.LookRotation(sedan.right);
            for(float t=0;t<1f;t+=Time.deltaTime/1.5f)
            {
                float f=Mathf.SmoothStep(0,1,t);
                Vector3 delta=Vector3.ProjectOnPlane(SidePoint(.70f)-player.transform.position,Vector3.up);
                player.MoveForInteraction(Vector3.ClampMagnitude(delta,Time.deltaTime*.85f),Time.deltaTime);
                if(t>.24f) view.SetActorHiddenDuringShot(true);
                view.SetFinaleEyePose(Vector3.Lerp(from,DriverEye,f),Quaternion.Slerp(fromRot,sedan.rotation,f));
                yield return null;
            }
            yield return AnimateDoor(64f,0f,.43f);
            SetObjective("Avluya giriliyor.");
            // Continuous world-space route, vehicle moves through the now open gate.
            Vector3 a=sedan.position,b=new Vector3(0,.01f,-22f),c=new Vector3(0,.01f,-17.9f),d=new Vector3(6.8f,.01f,-20.4f),e=parkedPosition;
            // Carry the hidden capsule with the car instead of leaving it at the panel.
            var capsule=player.GetComponent<CharacterController>();
            if(capsule) capsule.enabled=false;
            var seat=sedan.InverseTransformPoint(player.transform.position);
            try
            {
            for(float elapsed=0;elapsed<8.5f;elapsed+=Time.deltaTime)
            {
                float f=Mathf.SmoothStep(0,1,elapsed/8.5f);
                Vector3 pos=Route(a,b,c,d,e,f);
                Vector3 ahead=Route(a,b,c,d,e,Mathf.Min(1,f+.006f));
                Vector3 direction=Vector3.ProjectOnPlane(ahead-pos,Vector3.up);
                Quaternion heading=direction.sqrMagnitude>.000001f?Quaternion.LookRotation(direction):sedan.rotation;
                if(f>.84f) heading=Quaternion.Slerp(heading,parkedRotation,Mathf.InverseLerp(.84f,1f,f));
                sedan.SetPositionAndRotation(pos,heading);
                player.transform.SetPositionAndRotation(sedan.TransformPoint(seat),heading);
                // Stay at the physical driver seat during the complete park route.
                view.SetFinaleEyePose(DriverEye,sedan.rotation);
                yield return null;
            }
            sedan.SetPositionAndRotation(parkedPosition,parkedRotation);
            player.transform.position=sedan.TransformPoint(seat);
            }
            finally { if(capsule) capsule.enabled=true; }
            Physics.SyncTransforms();
            yield return ExitCar(true);
            HattesProgress.Commit(CompletedFlag);
            MetroCheckpoint.ClearAcademyArrivalPending();
            active=busy=waiting=false; objectives?.ClearFinaleObjective();
            if(arrivalFlashlight) arrivalFlashlight.SetArrivalStowed(true,false);
            UnlockActor();
        }

        private static Vector3 Route(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,float f)
        {
            // First half traverses the gate straight; second half follows a quadratic parking arc.
            if(f<.54f) return Vector3.Lerp(a,b,f/.54f);
            float t=Mathf.InverseLerp(.54f,1f,f), u=1-t;
            return u*u*u*b+3*u*u*t*c+3*u*t*t*d+t*t*t*e;
        }

        private void ReleasePointer()
        {
            if(pointerOwned) { PointerUiSession.End(); pointerOwned=false; }
            MobileControlManager.Instance?.SetInteractionFocus(false);
        }

        private void ShowCableUi()
        {
            if(cableCanvas==null)
            {
                var go=new GameObject("Academy_Cable_Interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                go.transform.SetParent(transform,false); cableCanvas=go.GetComponent<Canvas>();
                cableCanvas.renderMode=RenderMode.ScreenSpaceOverlay; cableCanvas.sortingOrder=110;
                var scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1280,720); scaler.matchWidthOrHeight=.5f;
                var footer=UiRect(go.transform,"Cable_Controls",new Vector2(.12f,.025f),new Vector2(.88f,.23f));
                var backdrop=footer.gameObject.AddComponent<Image>(); backdrop.color=new Color(.025f,.025f,.027f,.94f);
                status=UiText(footer,"Status",new Vector2(.03f,.55f),new Vector2(.97f,.98f),26);
                buttons=new Button[3];
                Color[] hues={new Color(.61f,.24f,.20f),new Color(.76f,.59f,.26f),new Color(.28f,.51f,.67f)};
                for(int i=0;i<3;i++)
                {
                    int index=i;
                    var r=UiRect(footer,"Connect_"+i,new Vector2(.035f+i*.285f,.10f),new Vector2(.295f+i*.285f,.52f));
                    var image=r.gameObject.AddComponent<Image>(); image.color=hues[i];
                    var btn=r.gameObject.AddComponent<Button>(); btn.targetGraphic=image; buttons[i]=btn;
                    UiText(r,"Label",Vector2.zero,Vector2.one,24).text=(i+1)+"  "+CableNames[i];
                    btn.onClick.AddListener(()=>ChooseCable(index));
                }
                var cancel=UiRect(footer,"Cancel",new Vector2(.89f,.10f),new Vector2(.98f,.52f));
                var cancelImage=cancel.gameObject.AddComponent<Image>(); cancelImage.color=new Color(.2f,.2f,.22f);
                var cancelButton=cancel.gameObject.AddComponent<Button>(); cancelButton.targetGraphic=cancelImage;
                UiText(cancel,"Label",Vector2.zero,Vector2.one,22).text="ÇIK";
                cancelButton.onClick.AddListener(()=>{if(focused && !busy) StartCoroutine(ClosePanel(false));});
            }
            cableCanvas.gameObject.SetActive(true); RefreshCableUi();
        }

        private void RefreshCableUi()
        {
            if(status==null) return;
            int count=0;
            for(int i=0;i<3;i++)
            {
                if(joined[i]) count++;
                buttons[i].interactable=!busy&&!joined[i];
            }
            status.text=busy?"Kablo yuvasına yerleştiriliyor…":count+"/3 BAĞLANDI  •  Çentikleri azdan çoğa izle";
        }

        private static RectTransform UiRect(Transform parent,string name,Vector2 min,Vector2 max)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false); r.anchorMin=min; r.anchorMax=max; r.offsetMin=Vector2.zero; r.offsetMax=Vector2.zero; return r;
        }
        private static Text UiText(Transform parent,string name,Vector2 min,Vector2 max,int size)
        {
            var t=UiRect(parent,name,min,max).gameObject.AddComponent<Text>();
            t.font=Resources.Load<Font>("PremiumMenu/MenuSans") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize=size; t.alignment=TextAnchor.MiddleCenter; t.color=new Color(.95f,.93f,.88f); t.raycastTarget=false; return t;
        }
        private void OnDestroy()
        {
            if(pointerOwned) ReleasePointer();
            if(arrivalFlashlight && arrivalFlashlight.ArrivalLocked) arrivalFlashlight.SetArrivalStowed(true,false);
        }
    }
}
